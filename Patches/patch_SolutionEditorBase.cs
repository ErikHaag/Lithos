using Lithos;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod;
using MonoMod.Cil;
using System;
using System.Collections.Generic;
using System.Linq;

[MonoModPatch("SolutionEditorBase")]
class patch_SolutionEditorBase
{
    [MonoModIgnore]
    [MonoModPublic]
    public static extern void RenderMaskedGloss(PartRenderer param_8686, Texture param_8687, Texture param_8688, Vector2 param_8689);

    /// <summary>
    /// Draws an atom falling into a hole.<br/>
    /// From Lithos.
    /// </summary>
    /// <param name="atomReference">The atom to start falling.</param>
    public void DrawFallingAtom(AtomReference atomReference) => ((SolutionEditorBase)(object)this).consumptionEffects.Add(new ConsumptionEffect((SolutionEditorBase)(object)this, atomReference));

    [MonoModILInject("layer_0_RenderPartBase")]
    public static void PatchRenderPartBase(MethodDefinition method, CustomAttribute attr)
    {
        Console.Write("[Lithos] Fixing Animismus Renderer.");
        ILCursor gremlin = new(new ILContext(method));

        {
            // tidy our offsets
            int o = 0;
            for (int i = 0; i < gremlin.Instrs.Count; i++)
            {
                gremlin.Instrs[i].Offset = o;
                o += gremlin.Instrs[i].GetSize();
            }
        }

        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Ldsfld && ((FieldReference)instr.Operand).Name == "animismusGlyph"))
        {
            Console.WriteLine("..if it existed.");
            throw new Exception();
        }
        Console.Write("\n");

        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Ldfld && ((FieldReference)instr.Operand).Name == "isProcessing",
            static instr => instr.OpCode == OpCodes.Brfalse || instr.OpCode == OpCodes.Brfalse_S
        ))
        {
            Console.WriteLine("[Lithos] Could not find isProcessing condition.");
            throw new Exception();
        }

        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Br || instr.OpCode == OpCodes.Br_S
        ))
        {
            Console.WriteLine("[Lithos] Could not find loop start.");
            throw new Exception();
        }
        Instruction loopBody = gremlin.Next;
        gremlin.Goto((Instruction)gremlin.Prev.Operand);

        if (!gremlin.TryGotoNext(MoveType.Before,
            static instr => instr.OpCode == OpCodes.Blt || instr.OpCode == OpCodes.Blt_S
        ))
        {
            Console.WriteLine("[Lithos] Could not find loop end.");
            throw new Exception();
        }
        gremlin.Next.Operand = loopBody;
        gremlin.Goto((Instruction)gremlin.Next.Operand);
        Console.WriteLine("[Lithos] Ok.");
        
        Console.WriteLine("[Lithos] Patching RenderPartBase.");
        gremlin.Index = 0;
        int ipsRef = -1;
        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.MatchLdarg0(),
            static instr => instr.MatchLdarg1(),
            static instr => instr.MatchLdarg2(),
            static instr =>
            {
                if (instr.OpCode != OpCodes.Callvirt)
                {
                    return false;
                }
                MethodReference m = (MethodReference)instr.Operand;
                return m.ReturnType.Name == "IntermediatePartState" && m.Name == "GetIntermState";
            },
            instr => instr.MatchStloc(out ipsRef)
        ))
        {
            Console.WriteLine("[Lithos] Could not find intermediate part state");
            throw new Exception();
        }

        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Ldarg_1,
            static instr => instr.OpCode == OpCodes.Callvirt && ((MethodReference)instr.Operand).Name == "HasAtoms",
            static instr => instr.OpCode == OpCodes.Brfalse
        ))
        {
            Console.WriteLine("[Lithos] Could not find HasAtoms condition.");
            throw new Exception();
        }

        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Call && ((MethodReference)instr.Operand).Name == "RenderArmLights"
        ))
        {
            Console.WriteLine("[Lithos] Could not find RAL call.");
            throw new Exception();
        }
        Instruction insertionInstruction = gremlin.Prev;

        if (!gremlin.TryGotoNext(MoveType.After,
            static instr => instr.OpCode == OpCodes.Ldfld && ((FieldReference)instr.Operand).Name == "attachedAtoms",
            static instr => instr.OpCode == OpCodes.Callvirt,
            static instr => instr.OpCode == OpCodes.Stloc_S,
            static instr => instr.OpCode == OpCodes.Br_S
        ))
        {
            Console.WriteLine("[Lithos] Could not find loop start.");
            throw new Exception();
        }
        gremlin.Goto((Instruction)gremlin.Prev.Operand);
        if (!gremlin.TryGotoNext(MoveType.After, static instr => instr.OpCode == OpCodes.Endfinally))
        {
            Console.WriteLine("[Lithos] Could not find loop exit.");
            throw new Exception();
        }
        Instruction ifEnd = gremlin.Next;
        gremlin.Goto(insertionInstruction, MoveType.After);

        TypeDefinition SEBType = method.DeclaringType.Resolve();
        MethodDefinition DWA = SEBType.Methods.First(static m => m.Name == nameof(DrawWheelAtoms));

        gremlin.Emit(OpCodes.Ldarg_0);
        gremlin.Emit(OpCodes.Ldarg_1);
        gremlin.Emit(OpCodes.Ldloc, ipsRef);
        gremlin.Emit(OpCodes.Callvirt, DWA);
        gremlin.Emit(OpCodes.Brtrue, ifEnd);
        
        Console.WriteLine("[Lithos] Ok.");
    }

    public bool DrawWheelAtoms(Part part, IntermediatePartState ips)
    {
        if (!MutableWheel.MaybeGetWheel(part.GetType(), out MutableWheel wheel))
        {
            return false;
        }
        Molecule m = wheel.LoadMolecule(((SolutionEditorBase)(object)this).GetSimulation().GetSimState(part));
        Editor.RenderMolecule(m, ips.pos, new(0, 0), ips.rotation, 1f, 1f, 1f, false, ((SolutionEditorBase)(object)this));
        return true;
    }
}
