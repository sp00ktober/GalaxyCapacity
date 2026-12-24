using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace GalaxyCapacity.Tests.Support;

// A method's IL as Harmony transpiler input (Harmony's own reader needs the Mono runtime): branch operands are labels, locals and
// arguments are their numbers, members are resolved.
internal static class IlReader
{
    internal static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)).ToDictionary(opCode => opCode.Value);

    internal static List<CodeInstruction> Read(MethodBase method)
    {
        var il = method.GetMethodBody().GetILAsByteArray();
        var module = method.Module;
        var labels = new Dictionary<int, Label>();
        var generator = new DynamicMethod("labels", typeof(void), Type.EmptyTypes).GetILGenerator();
        Label LabelAt(int offset) => labels.TryGetValue(offset, out var label) ? label : labels[offset] = generator.DefineLabel();
        var list = new List<CodeInstruction>();
        var starts = new List<int>();
        for (var position = 0; position < il.Length;)
        {
            starts.Add(position);
            var code = il[position] == 0xFE ? Codes[(short)(0xFE00 | il[position + 1])] : Codes[il[position]];
            position += code.Size;
            object operand = null;
            switch (code.OperandType)
            {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: operand = LabelAt(position + 1 + (sbyte)il[position]); position += 1; break;
                case OperandType.InlineBrTarget: operand = LabelAt(position + 4 + BitConverter.ToInt32(il, position)); position += 4; break;
                case OperandType.ShortInlineI: operand = (sbyte)il[position]; position += 1; break;
                case OperandType.ShortInlineVar: operand = (int)il[position]; position += 1; break;
                case OperandType.InlineVar: operand = (int)BitConverter.ToUInt16(il, position); position += 2; break;
                case OperandType.InlineI: operand = BitConverter.ToInt32(il, position); position += 4; break;
                case OperandType.InlineI8: operand = BitConverter.ToInt64(il, position); position += 8; break;
                case OperandType.ShortInlineR: operand = BitConverter.ToSingle(il, position); position += 4; break;
                case OperandType.InlineR: operand = BitConverter.ToDouble(il, position); position += 8; break;
                case OperandType.InlineString: operand = module.ResolveString(BitConverter.ToInt32(il, position)); position += 4; break;
                case OperandType.InlineSwitch:
                    var count = BitConverter.ToInt32(il, position);
                    var end = position + 4 + 4 * count;
                    operand = Enumerable.Range(0, count).Select(n => LabelAt(end + BitConverter.ToInt32(il, position + 4 + 4 * n))).ToArray();
                    position = end;
                    break;
                case OperandType.InlineField:
                case OperandType.InlineMethod:
                case OperandType.InlineTok:
                case OperandType.InlineType:
                    operand = module.ResolveMember(BitConverter.ToInt32(il, position), null, null); position += 4; break;
                default: throw new NotSupportedException(code.Name);
            }
            list.Add(new CodeInstruction(code, operand));
        }
        foreach (var (offset, label) in labels)
            list[starts.IndexOf(offset)].labels.Add(label);
        // Exception blocks as HarmonyX 2.9.0 marks them, per clause: its try's start, its handler's last instruction, its handler's start.
        int At(int offset) => starts.IndexOf(offset);
        foreach (var clause in method.GetMethodBody().ExceptionHandlingClauses)
        {
            list[At(clause.TryOffset)].blocks.Add(new ExceptionBlock(ExceptionBlockType.BeginExceptionBlock));
            list[starts.FindLastIndex(start => start < clause.HandlerOffset + clause.HandlerLength)].blocks.Add(new ExceptionBlock(ExceptionBlockType.EndExceptionBlock));
            var (at, begin) = clause.Flags switch
            {
                ExceptionHandlingClauseOptions.Clause => (At(clause.HandlerOffset), new ExceptionBlock(ExceptionBlockType.BeginCatchBlock, clause.CatchType)),
                ExceptionHandlingClauseOptions.Filter => (At(clause.FilterOffset), new ExceptionBlock(ExceptionBlockType.BeginExceptFilterBlock)),
                ExceptionHandlingClauseOptions.Finally => (At(clause.HandlerOffset), new ExceptionBlock(ExceptionBlockType.BeginFinallyBlock)),
                _ => (At(clause.HandlerOffset), new ExceptionBlock(ExceptionBlockType.BeginFaultBlock))
            };
            list[at].blocks.Add(begin);
        }
        return list;
    }
}
