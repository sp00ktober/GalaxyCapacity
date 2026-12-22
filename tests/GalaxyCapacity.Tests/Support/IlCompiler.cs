using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace GalaxyCapacity.Tests.Support;

// Makes a runnable method of a game method's IL as a transpiler changed it, so that the patched game code can run without Harmony's
// runtime patching, which this runtime lacks. The method gets the original's signature and owner, and sees its private members.
internal static class IlCompiler
{
    internal static DynamicMethod Compile(MethodInfo original, IEnumerable<CodeInstruction> code)
    {
        var parameters = original.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        var method = new DynamicMethod(original.Name + "_patched", original.ReturnType, parameters, original.DeclaringType, skipVisibility: true);
        var il = method.GetILGenerator();
        var locals = original.GetMethodBody().LocalVariables.Select(local => il.DeclareLocal(local.LocalType, local.IsPinned)).ToList();
        var labels = new Dictionary<Label, Label>();
        Label Real(Label label) => labels.TryGetValue(label, out var real) ? real : labels[label] = il.DefineLabel();
        foreach (var instruction in code)
        {
            foreach (var label in instruction.labels)
                il.MarkLabel(Real(label));
            Emit(il, locals, Real, instruction);
        }
        return method;
    }

    private static void Emit(ILGenerator il, List<LocalBuilder> locals, Func<Label, Label> real, CodeInstruction instruction)
    {
        var opcode = instruction.opcode;
        var operand = instruction.operand;
        switch (opcode.OperandType)
        {
            case OperandType.InlineNone: il.Emit(opcode); break;
            // Short branches may no longer reach after an insertion: use the long form.
            case OperandType.ShortInlineBrTarget: il.Emit(IlReader.Codes.Values.Single(code => code.Name == opcode.Name.TrimEnd('s').TrimEnd('.')), real((Label)operand)); break;
            case OperandType.InlineBrTarget: il.Emit(opcode, real((Label)operand)); break;
            case OperandType.InlineSwitch: il.Emit(opcode, ((Label[])operand).Select(real).ToArray()); break;
            case OperandType.ShortInlineI: il.Emit(opcode, (sbyte)operand); break;
            case OperandType.InlineI: il.Emit(opcode, (int)operand); break;
            case OperandType.InlineI8: il.Emit(opcode, (long)operand); break;
            case OperandType.ShortInlineR: il.Emit(opcode, (float)operand); break;
            case OperandType.InlineR: il.Emit(opcode, (double)operand); break;
            case OperandType.InlineString: il.Emit(opcode, (string)operand); break;
            case OperandType.ShortInlineVar:
            case OperandType.InlineVar:
                if (opcode.Name.Contains("loc"))
                    il.Emit(opcode.OperandType == OperandType.ShortInlineVar ? Long(opcode) : opcode, locals[(int)operand]);
                else if (opcode.OperandType == OperandType.ShortInlineVar)
                    il.Emit(opcode, (byte)(int)operand);
                else
                    il.Emit(opcode, (short)(int)operand);
                break;
            default:
                switch (operand)
                {
                    case MethodInfo method: il.Emit(opcode, method); break;
                    case ConstructorInfo constructor: il.Emit(opcode, constructor); break;
                    case FieldInfo field: il.Emit(opcode, field); break;
                    case Type type: il.Emit(opcode, type); break;
                    default: throw new NotSupportedException($"{opcode.Name} {operand}");
                }
                break;
        }
    }

    // ldloc.s -> ldloc: a LocalBuilder is taken by the long forms.
    private static OpCode Long(OpCode opcode) => IlReader.Codes.Values.Single(code => code.Name == opcode.Name.Substring(0, opcode.Name.Length - 2));
}
