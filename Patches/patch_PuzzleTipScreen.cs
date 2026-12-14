using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod;
using MonoMod.Cil;
using Quintessential;
using System;
using System.IO;
using System.Linq;

[MonoModPatch("PuzzleTipScreen")]
public class patch_PuzzleTipScreen
{
    [MonoModILInject(".ctor")]
    public static void PatchConstructor(MethodDefinition method, CustomAttribute attr)
    {
        Console.WriteLine("[Lithos] Patching PuzzleTipScreen Solution");
        ILCursor gremlin = new(new ILContext(method));
        if (!gremlin.TryGotoNext(MoveType.Before,
            static instr => instr.OpCode == OpCodes.Ldstr && ((string)instr.Operand) == "Content"
        ))
        {
            Console.WriteLine("[Lithos] Could not find first string load.");
            throw new Exception();
        }
        int head = gremlin.Index;

        FieldReference fileNameFR = null;
        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Ldarg_1,
            instr =>
            {
                if (instr.OpCode != OpCodes.Ldfld)
                {
                    return false;
                }
                fileNameFR = (FieldReference)instr.Operand;
                return fileNameFR.Name == "fileName";
            }))
        {
            Console.WriteLine("[Lithos] Could not find fileName read.");
            throw new Exception();
        }

        if (!gremlin.TryGotoNext(MoveType.Before,
        static instr => instr.OpCode == OpCodes.Call && ((MethodReference)instr.Operand).Name == "GetSolutionAt"
    ))
        {
            Console.WriteLine("[Lithos] Could not find solution getter.");
            throw new Exception();
        }
        int tail = gremlin.Index;

        TypeDefinition selfTD = method.DeclaringType.Resolve();
        MethodDefinition LCSPMR = selfTD.Methods.First(m => m.IsStatic && m.Name == nameof(LithosCompleteSolutionPath));

        gremlin.Index = head;
        gremlin.RemoveRange(tail - head);
        gremlin.Emit(OpCodes.Ldarg_1);
        gremlin.Emit(OpCodes.Ldfld, fileNameFR);
        gremlin.Emit(OpCodes.Call, LCSPMR);

        Console.WriteLine("[Lithos] Ok.");
    }

    private static string LithosCompleteSolutionPath(string fileName)
    {
        string[] exts = [".solution", ".solution.json", ".solution.jsonc"];
        for (int i = QuintessentialLoader.ModContentDirectories.Count - 1; i >= 0; i--)
        {
            string intermediaryPath = Path.Combine(QuintessentialLoader.ModContentDirectories[i], "Content", "tips", fileName);
            foreach (string ext in exts)
            {
                string completePath = intermediaryPath + ext;
                //Lithos.LithosMod.Instance.Log.Debug(completePath);
                if (File.Exists(completePath))
                {
                    return completePath;
                }
            }
        }
        // return default
        return Path.Combine("Content", "tips", fileName + ".solution");
    }
}
