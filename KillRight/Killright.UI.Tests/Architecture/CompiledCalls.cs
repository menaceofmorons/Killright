using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace Killright.UI.Tests.Architecture;

internal sealed record Instruction(OpCode Code, MemberInfo? Member, int? Constant);

internal static class CompiledCalls
{
    private static readonly IReadOnlyDictionary<short, OpCode> Codes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => code.Value);

    public static IReadOnlyList<Instruction> Of(MethodInfo method)
    {
        var body = method.GetMethodBody()!.GetILAsByteArray()!;
        var typeArguments = method.DeclaringType!.GetGenericArguments();
        var instructions = new List<Instruction>();
        var offset = 0;

        while (offset < body.Length)
        {
            short value = body[offset++];

            if (value == 0xFE)
                value = unchecked((short)(0xFE00 | body[offset++]));

            var code = Codes[value];
            MemberInfo? member = null;
            int? constant = code.Value is >= 0x16 and <= 0x1E ? code.Value - 0x16 : null;

            if (code.OperandType is OperandType.InlineMethod or OperandType.InlineField or OperandType.InlineType or OperandType.InlineTok)
                member = method.Module.ResolveMember(BitConverter.ToInt32(body, offset), typeArguments, Type.EmptyTypes);
            else if (code == OpCodes.Ldc_I4)
                constant = BitConverter.ToInt32(body, offset);
            else if (code == OpCodes.Ldc_I4_S)
                constant = (sbyte)body[offset];

            offset += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(body, offset)),
                _ => 4
            };

            instructions.Add(new Instruction(code, member, constant));
        }

        return instructions;
    }

    public static bool Uses(this IEnumerable<Instruction> instructions, Type owner, string name) =>
        instructions.Any(instruction => instruction.Member is { } member && member.DeclaringType == owner && member.Name == name);

    public static int Construction(this IReadOnlyList<Instruction> instructions, Type type)
    {
        for (var index = 0; index < instructions.Count; index++)
        {
            if (instructions[index].Code == OpCodes.Newobj && instructions[index].Member!.DeclaringType == type)
                return index;
        }

        Assert.Fail($"{type.Name} is not constructed");
        return -1;
    }

    public static IReadOnlyList<Instruction> ArgumentsOf(this IReadOnlyList<Instruction> instructions, Type type)
    {
        var end = instructions.Construction(type);
        var start = end;

        while (start > 0 && !ConstructsAKillrightType(instructions[start - 1]))
            start--;

        return instructions.Skip(start).Take(end - start).ToArray();
    }

    private static bool ConstructsAKillrightType(Instruction instruction) =>
        instruction.Code == OpCodes.Newobj
        && instruction.Member!.DeclaringType!.Assembly.GetName().Name!.StartsWith("Killright.", StringComparison.Ordinal);
}
