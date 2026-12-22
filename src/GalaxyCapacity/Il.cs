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
