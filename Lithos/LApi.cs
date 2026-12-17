using Lithos.Components;
using Quintessential;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace Lithos;

public static class LApi
{
    public static readonly OrderedDictionary<Identifier, List<Tuple<Identifier, AfterNativeRecipesHandler>>> AfterNativeRecipesHandlers = [];

    private static readonly Dictionary<Identifier, Tip> registeredTips = [];

    public static ReadOnlyDictionary<Identifier, Tip> RegisteredTips => registeredTips.AsReadOnly();

    private static readonly List<Tuple<string, string, string>> tipBatches = [];

    /// <summary>
    /// Use only as a last resort!
    /// </summary>
    public static void AddHandler(Identifier partId, Identifier handlerId, AfterNativeRecipesHandler handler, bool insertBeginning = false)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!AfterNativeRecipesHandlers.TryGetValue(partId, out List<Tuple<Identifier, AfterNativeRecipesHandler>> partHandlers))
        {
            partHandlers = [];
            AfterNativeRecipesHandlers.Add(partId, partHandlers);
        }
        if (partHandlers.Any(item => item.Item1 == handlerId))
        {
            throw new Exception($"We already have a handler for \"{partId}\" named \"{handlerId}.");
        }
        partHandlers = [.. insertBeginning
            ? partHandlers.Prepend(new(handlerId, handler))
            : partHandlers.Append(new(handlerId, handler))];
    }

    /// <summary>
    /// Inform Lithos to load a batch of puzzles with a common filename prefix as tip puzzles
    /// </summary>
    /// <param name="mod">The mod instance</param>
    /// <param name="tipPrefix">the filename prefix</param>
    /// <param name="campaignName">The name of the campaign these are for</param>
    public static void PrepareTipPuzzles(QuintessentialMod mod, string tipPrefix, string campaignName)
    {
        tipBatches.Add(new Tuple<string, string, string>(mod.Meta.PathToDirectory, tipPrefix, campaignName));
    }

    internal static void LoadTipPuzzles()
    {
        foreach (var batch in tipBatches)
        {
            // collect files names
            string puzzleDir = Path.Combine(batch.Item1, "Puzzles");
            string[] files = [.. Directory.GetFiles(puzzleDir)
            .Select(static p => {
                string v = Path.GetFileName(p);
                return v[..v.IndexOf('.')];
                })
            .Where(p => p.StartsWith(batch.Item2))
            ];

            // create array
            Puzzle[] tips = new Puzzle[files.Length];

            // load them into memory
            int j = 0;
            for (int i = 0; i < files.Length; i++)
            {
                if (QuintessentialLoader.TryLoadPuzzle(puzzleDir, files[i], batch.Item3, out Puzzle tipPuzzle))
                {
                    tips[j++] = tipPuzzle;
                }
            }

            // populate array
            int oldLen = Puzzles.tipPuzzles.Length;
            Array.Resize(ref Puzzles.tipPuzzles, oldLen + j);
            for (int i = 0; i < j; i++)
            {
                Puzzles.tipPuzzles[oldLen + i] = tips[i];
            }

            int failCount = files.Length - j;
            if (failCount > 0)
            {
                LithosMod.Instance.Log.Warn("Could not load " + failCount.ToString() + " tip puzzles from the campaign " + batch.Item3);
            }
        }
    }

    /// <summary>
    /// Register a tip to later assign to a puzzle, call this function before PostLoad
    /// </summary>
    /// <param name="id">The identifier for this tip, will become the <paramref name="tip"/>'s id field</param>
    /// <param name="tip">The tip to assign after puzzle loading.</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> contains an equals sign character</exception>
    public static void RegisterTip(Identifier id, Tip tip)
    {
        if (id.namespc.Contains('=') || id.name.Contains('='))
        {
            throw new ArgumentException("Id must not contain an equal sign (=).");
        }
        tip.id = id.ToString();
        registeredTips.Add(id, tip);
    }

    internal static void PopulateTips()
    {
        foreach (Puzzle puzzle in Puzzles.campaignPuzzles.Concat(Puzzles.GetJournalPuzzles()))
        {
            if (puzzle.TryGetComponent(TipAdder.Id, out var component))
            {
                ((TipAdder)component).ApplyTip();
            }
        }
    }

    public delegate void AfterNativeRecipesHandler(Sim sim, Part part, PartSimState simState, bool isCycleStart);
}
