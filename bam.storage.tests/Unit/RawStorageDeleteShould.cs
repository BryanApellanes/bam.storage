using Bam.Application.TestClasses;
using Bam.Encryption;
using Bam.Storage;
using Bam.Storage.Encryption;
using Bam.Test;

namespace Bam.Application.Unit;

/// <summary>
/// Pins <see cref="IRawStorage.DeleteHashHexString"/> for every file-system raw storage, always through the
/// interface, the way bam.data.objects holds it (bam.data.objects#20).
/// </summary>
[UnitTestMenu("RawStorageDeleteShould")]
public class RawStorageDeleteShould : UnitTestMenuContainer
{
    [UnitTest]
    public void DeleteFromFsRawStorage()
    {
        string root = Root(nameof(DeleteFromFsRawStorage));
        When.A<IRawStorage>("deletes a value from FsRawStorage by its hash", () => new FsRawStorage(root), Exercise)
            .TheTest
            .ShouldPass<DeleteOutcome>(AssertDeleted)
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void DeleteFromFsSlottedStorage()
    {
        string root = Root(nameof(DeleteFromFsSlottedStorage));
        When.A<IRawStorage>("deletes a value from FsSlottedStorage by its hash", () => new FsSlottedStorage(root), Exercise)
            .TheTest
            .ShouldPass<DeleteOutcome>(AssertDeleted)
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void DeleteFromOpaqueFsRawStorage()
    {
        string root = Root(nameof(DeleteFromOpaqueFsRawStorage));
        When.A<IRawStorage>("loads and deletes an opaque value through IRawStorage (bam.storage#11)",
                () => new OpaqueFsRawStorage(new AesKey(), new InMemoryHmacKeyProvider(), root), Exercise)
            .TheTest
            .ShouldPass<DeleteOutcome>(AssertDeleted)
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void DeleteFromOpaqueFsSlottedStorage()
    {
        // OpaqueFsSlottedStorage only has the working-directory root; the random values keep the run's hashes unique.
        When.A<IRawStorage>("deletes an opaque value from OpaqueFsSlottedStorage by its hash",
                () => new OpaqueFsSlottedStorage(new AesKey(), new InMemoryHmacKeyProvider()), Exercise)
            .TheTest
            .ShouldPass<DeleteOutcome>(AssertDeleted)
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseABlankHashInEveryStorage()
    {
        string root = Root(nameof(RefuseABlankHashInEveryStorage));
        When.A<List<IRawStorage>>("refuses a null, empty or whitespace hash in all four storages",
                () => new List<IRawStorage>
                {
                    new FsRawStorage(Path.Combine(root, "raw")),
                    new FsSlottedStorage(Path.Combine(root, "slotted")),
                    new OpaqueFsRawStorage(new AesKey(), new InMemoryHmacKeyProvider(), Path.Combine(root, "opaque")),
                    new OpaqueFsSlottedStorage(new AesKey(), new InMemoryHmacKeyProvider())
                },
                storages =>
                {
                    List<string> accepted = new List<string>();
                    foreach (IRawStorage storage in storages)
                    {
                        foreach (string? blank in new string?[] { null, "", " ", "\t" })
                        {
                            try
                            {
                                storage.DeleteHashHexString(blank!);
                                accepted.Add($"{storage.GetType().Name} '{blank}'");
                            }
                            catch (ArgumentException)
                            {
                            }
                        }
                    }

                    return accepted;
                })
            .TheTest
            .ShouldPass<List<string>>((because, accepted) =>
                because.ItsTrue($"every storage throws ArgumentException for each blank hash (accepted: {string.Join(", ", accepted)})", accepted.Count == 0))
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void PruneWhatAnEarlierDeleteLeft()
    {
        string root = Root(nameof(PruneWhatAnEarlierDeleteLeft));
        When.A<IRawStorage>("prunes the empty directories of a value whose file is already gone", () => new FsSlottedStorage(root), storage =>
            {
                IRawData data = new RawData("orphan ".RandomLetters(16));
                IStorageSlot slot = storage.Save(data);
                File.Delete(slot.FullName!);
                string directory = Path.GetDirectoryName(slot.FullName!)!;
                bool chainBefore = Directory.Exists(directory);
                bool deleted = storage.DeleteHashHexString(data.HashHexString);
                return new OrphanOutcome(chainBefore, deleted, Directory.Exists(directory), Directory.Exists(root));
            })
            .TheTest
            .ShouldPass<OrphanOutcome>((because, outcome) =>
            {
                because.ItsTrue("the empty chain is there before", outcome.ChainBefore);
                because.ItsTrue("delete reports nothing was stored", !outcome.Deleted);
                because.ItsTrue("and removes the chain", !outcome.ChainAfter);
                because.ItsTrue("but not the root", outcome.RootKept);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    [UnitTest]
    public void PruneOnlyEmptyDirectoriesUnderTheRoot()
    {
        string root = Root(nameof(PruneOnlyEmptyDirectoriesUnderTheRoot));
        When.A<string>("prunes empty directories up to, and never past, the root", () => root, top =>
            {
                string data = Path.Combine(top, "data");
                string sibling = Path.Combine(top, "data2");
                string kept = Path.Combine(data, "ab", "cd");
                string emptied = Path.Combine(data, "ab", "ef", "01");
                Directory.CreateDirectory(kept);
                File.WriteAllText(Path.Combine(kept, "dat"), "x");
                Directory.CreateDirectory(emptied);
                Directory.CreateDirectory(Path.Combine(sibling, "zz"));

                EmptyDirectories.Prune(emptied, data);
                bool emptiedGone = !Directory.Exists(emptied) && !Directory.Exists(Path.GetDirectoryName(emptied));
                bool stoppedAtNonEmpty = Directory.Exists(Path.Combine(data, "ab"));

                // Emptying the whole store still leaves the root.
                File.Delete(Path.Combine(kept, "dat"));
                EmptyDirectories.Prune(kept, data);
                bool rootKept = Directory.Exists(data) && !Directory.Exists(Path.Combine(data, "ab"));

                // A directory outside the root, including a sibling whose name starts with the root's, is untouched.
                EmptyDirectories.Prune(Path.Combine(sibling, "zz"), data);
                bool siblingKept = Directory.Exists(Path.Combine(sibling, "zz"));

                // A null or empty root removes nothing.
                string loose = Path.Combine(top, "loose", "x");
                Directory.CreateDirectory(loose);
                EmptyDirectories.Prune(loose, null);
                EmptyDirectories.Prune(loose, "");
                bool noRootNoPrune = Directory.Exists(loose);

                // The root itself, passed as the start, stays.
                EmptyDirectories.Prune(data, data);
                return new PruneOutcome(emptiedGone, stoppedAtNonEmpty, rootKept, siblingKept, noRootNoPrune, Directory.Exists(data));
            })
            .TheTest
            .ShouldPass<PruneOutcome>((because, outcome) =>
            {
                because.ItsTrue("an emptied chain is removed", outcome.EmptiedGone);
                because.ItsTrue("pruning stops at a directory that isn't empty", outcome.StoppedAtNonEmpty);
                because.ItsTrue("emptying the store leaves the root", outcome.RootKeptWhenEmptied);
                because.ItsTrue("a prefix-named sibling of the root is untouched", outcome.SiblingKept);
                because.ItsTrue("a null or empty root removes nothing", outcome.NoRootNoPrune);
                because.ItsTrue("the root itself, passed as the start, stays", outcome.RootKeptAsStart);
            })
            .SoBeHappy()
            .UnlessItFailed();
    }

    private static DeleteOutcome Exercise(IRawStorage storage)
    {
        IRawData doomed = new RawData("doomed ".RandomLetters(16));
        IRawData kept = new RawData("kept ".RandomLetters(16));
        IStorageSlot doomedSlot = storage.Save(doomed);
        storage.Save(kept);

        string loaded = System.Text.Encoding.UTF8.GetString(storage.LoadHashHexString(doomed.HashHexString).Value);
        bool fileBefore = File.Exists(doomedSlot.FullName);
        bool deleted = storage.DeleteHashHexString(doomed.HashHexString);
        bool fileAfter = File.Exists(doomedSlot.FullName);
        bool loadFails = false;
        try
        {
            storage.LoadHashHexString(doomed.HashHexString);
        }
        catch (Exception)
        {
            loadFails = true;
        }

        bool deletedAgain = storage.DeleteHashHexString(doomed.HashHexString);
        string keptLoaded = System.Text.Encoding.UTF8.GetString(storage.LoadHashHexString(kept.HashHexString).Value);
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(RootOf(storage)));
        string? doomedDirectory = Path.GetDirectoryName(Path.GetFullPath(doomedSlot.FullName!));
        bool directoryGone = doomedDirectory is not null && !Directory.Exists(doomedDirectory);
        bool noEmptyDirectories = true;
        for (string? current = doomedDirectory; current is not null && current.Length > root.Length; current = Path.GetDirectoryName(current))
        {
            if (Directory.Exists(current) && !Directory.EnumerateFileSystemEntries(current).Any())
            {
                noEmptyDirectories = false;
            }
        }

        // Leave nothing behind, so the working-directory store doesn't grow run over run. The root has to survive the
        // delete that empties the store.
        bool keptDeleted = storage.DeleteHashHexString(kept.HashHexString);
        bool rootKept = Directory.Exists(root);
        return new DeleteOutcome(loaded == doomed.ToString(), fileBefore, deleted, fileAfter, loadFails, deletedAgain, keptLoaded == kept.ToString(),
            directoryGone, noEmptyDirectories, rootKept, keptDeleted);
    }

    private static void AssertDeleted(Because because, DeleteOutcome outcome)
    {
        because.ItsTrue("loads the value through IRawStorage before the delete", outcome.LoadedBefore);
        because.ItsTrue("the slot's file exists before the delete", outcome.FileBefore);
        because.ItsTrue("delete reports it removed the value", outcome.Deleted);
        because.ItsTrue("the slot's file is gone", !outcome.FileAfter);
        because.ItsTrue("loading the deleted value fails", outcome.LoadFailsAfter);
        because.ItsTrue("a second delete reports nothing was there", !outcome.DeletedAgain);
        because.ItsTrue("another value stays loadable", outcome.OtherKept);
        because.ItsTrue("the deleted value's segment directory is gone, so its hash isn't left on disk", outcome.DirectoryGone);
        because.ItsTrue("no directory between it and the root is left empty", outcome.NoEmptyDirectories);
        because.ItsTrue("the storage root itself stays", outcome.RootKept);
        because.ItsTrue("the other value deletes too", outcome.KeptDeleted);
    }

    private static string RootOf(IRawStorage storage)
    {
        return storage switch
        {
            ISlottedStorage slotted => slotted.RootHolder.FullName!,
            FsRawStorage raw => raw.RootHolder.FullName!,
            _ => throw new ArgumentException($"no root for {storage.GetType().Name}", nameof(storage))
        };
    }

    private static string Root(string name)
    {
        string root = Path.Combine(Environment.CurrentDirectory, nameof(RawStorageDeleteShould), name);
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }

        return root;
    }

    private sealed record OrphanOutcome(bool ChainBefore, bool Deleted, bool ChainAfter, bool RootKept);

    private sealed record PruneOutcome(bool EmptiedGone, bool StoppedAtNonEmpty, bool RootKeptWhenEmptied, bool SiblingKept, bool NoRootNoPrune, bool RootKeptAsStart);

    private sealed record DeleteOutcome(bool LoadedBefore, bool FileBefore, bool Deleted, bool FileAfter, bool LoadFailsAfter, bool DeletedAgain, bool OtherKept,
        bool DirectoryGone, bool NoEmptyDirectories, bool RootKept, bool KeptDeleted);
}
