using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace GalaxyCapacity;

// Helpers of the transpilers. Each one counts its sites, so a changed game fails at patch time and not as wrong behaviour.
internal static class Il
{
    internal static void RequireCount(int found, int expected, string what)
    {
        if (found != expected)
            throw new InvalidOperationException($"{what}: found {found}, expected {expected}");
    }

    internal static MethodInfo Own(Type type, string name) => AccessTools.Method(type, name) ?? throw new MissingMethodException(type.Name, name);

    // Indexes of the loads of a constant.
    internal static List<int> Constants(List<CodeInstruction> code, int value) =>
        Enumerable.Range(0, code.Count).Where(index => code[index].LoadsConstant(value)).ToList();

    // Puts what make returns right after each instruction at the indexes, so the game's instruction (and any label on it) stays.
    internal static List<CodeInstruction> InsertAfter(List<CodeInstruction> code, IEnumerable<int> indexes, Func<IEnumerable<CodeInstruction>> make)
    {
        foreach (var index in indexes.OrderByDescending(index => index))
            code.InsertRange(index + 1, make());
        return code;
    }

    // After each load of the constant: the extra arguments of helper (the game's value is on the stack), then its call.
    internal static List<CodeInstruction> HelpConstant(IEnumerable<CodeInstruction> code, int value, int expected, string where, MethodInfo helper,
        params CodeInstruction[] arguments)
    {
        var list = code.ToList();
        var sites = Constants(list, value);
        RequireCount(sites.Count, expected, $"{where} loads of {value}");
        return InsertAfter(list, sites, () => arguments.Select(argument => new CodeInstruction(argument.opcode, argument.operand))
            .Append(new CodeInstruction(OpCodes.Call, helper)));
    }

    internal static CodeInstruction This() => new(OpCodes.Ldarg_0);

    // HarmonyX 2.6 to 2.11 (BepInEx 5.4.20 and later) drops a leave next to an exception block marker and lets the block's own end
    // jump to the block's end (BepInEx/HarmonyX#96), so a lock at the end of a loop no longer jumps back to the loop's head. A nop
    // after each such leave keeps it, as 2.12 does; the extra leave behind it is never reached. Not needed once BepInEx ships 2.12.
    internal static List<CodeInstruction> KeepLeaves(List<CodeInstruction> code)
    {
        for (var index = code.Count - 1; index >= 0; index--)
        {
            var leave = code[index];
            if (leave.opcode != OpCodes.Leave && leave.opcode != OpCodes.Leave_S)
                continue;
            if (leave.blocks.Any(block => block.blockType != ExceptionBlockType.EndExceptionBlock))
                throw new InvalidOperationException("a leave starts an exception block");
            var next = index + 1 < code.Count ? code[index + 1] : null;
            if (leave.blocks.Count == 0 && (next == null || next.blocks.Count == 0))
                continue;
            var added = new List<CodeInstruction> { new(OpCodes.Nop) };
            // A leave that ends a handler gives its end markers to a second nop, so the first one keeps them off its neighbour.
            if (leave.blocks.Count > 0)
            {
                added.Add(new CodeInstruction(OpCodes.Nop) { blocks = leave.blocks });
                leave.blocks = new List<ExceptionBlock>();
            }
            code.InsertRange(index + 1, added);
        }
        return code;
    }

    // The local a ldloc names, or -1.
    internal static int LoadedLocal(CodeInstruction instruction)
    {
        var opcode = instruction.opcode;
        if (opcode == OpCodes.Ldloc_0) return 0;
        if (opcode == OpCodes.Ldloc_1) return 1;
        if (opcode == OpCodes.Ldloc_2) return 2;
        if (opcode == OpCodes.Ldloc_3) return 3;
        if (opcode == OpCodes.Ldloc || opcode == OpCodes.Ldloc_S)
            return instruction.operand is LocalBuilder local ? local.LocalIndex : Convert.ToInt32(instruction.operand, System.Globalization.CultureInfo.InvariantCulture);
        return -1;
    }
}
