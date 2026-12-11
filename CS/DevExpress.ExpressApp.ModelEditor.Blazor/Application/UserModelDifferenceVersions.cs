using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class UserModelDifferenceVersions {
        sealed class Entry {
            public long EditorSaves;
            public long AllSaves;
            public readonly List<Holder> Holders = new List<Holder>(1);
            public bool Removed;
        }
        readonly ConcurrentDictionary<string, Entry> entries = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);

        public Holder Hold(string key, Action? editorSaved = null) {
            return new Holder(this, key, editorSaved);
        }
        public int HeldKeys { get { return entries.Count; } }

        public sealed class Holder : IDisposable {
            readonly UserModelDifferenceVersions owner;
            readonly Action? editorSaved;
            readonly Entry entry;
            bool disposed;

            internal Holder(UserModelDifferenceVersions owner, string key, Action? editorSaved) {
                this.owner = owner;
                this.editorSaved = editorSaved;
                Key = key;
                while(true) {
                    Entry current = owner.entries.GetOrAdd(key, static _ => new Entry());
                    lock(current) {
                        if(!current.Removed) {
                            current.Holders.Add(this);
                            entry = current;
                            return;
                        }
                    }
                }
            }
            public string Key { get; }
            public long EditorSaves {
                get {
                    lock(entry) {
                        return entry.EditorSaves;
                    }
                }
            }
            public long AllSaves {
                get {
                    lock(entry) {
                        return entry.AllSaves;
                    }
                }
            }
            public bool TrySaveByApplication(long loadedEditorSaves, Action save) {
                lock(entry) {
                    if(disposed || entry.EditorSaves != loadedEditorSaves) {
                        return false;
                    }
                    save();
                    entry.AllSaves++;
                    return true;
                }
            }
            public bool TrySaveByModelEditor(long lastReadAllSaves, bool askStore, Func<bool> storeHoldsWhatWasRead, Func<bool> save, out long allSaves) {
                List<Action>? toTell = null;
                bool? heldBeforeLock = null;
                long allSavesBeforeRead = 0;
                if(askStore) {
                    lock(entry) {
                        allSavesBeforeRead = entry.AllSaves;
                    }
                    heldBeforeLock = storeHoldsWhatWasRead();
                }
                lock(entry) {
                    ObjectDisposedException.ThrowIf(disposed, this);
                    allSaves = entry.AllSaves;
                    if(askStore || entry.AllSaves != lastReadAllSaves) {
                        bool holds = heldBeforeLock.HasValue && entry.AllSaves == allSavesBeforeRead ? heldBeforeLock.Value : storeHoldsWhatWasRead();
                        if(!holds) {
                            return false;
                        }
                    }
                    if(save()) {
                        entry.EditorSaves++;
                        entry.AllSaves++;
                        foreach(Holder holder in entry.Holders) {
                            if(holder != this && holder.editorSaved != null) {
                                toTell ??= new List<Action>();
                                toTell.Add(holder.editorSaved);
                            }
                        }
                    }
                    allSaves = entry.AllSaves;
                }
                if(toTell != null) {
                    foreach(Action tell in toTell) {
                        try {
                            tell();
                        }
                        catch(Exception e) {
                            Tracing.Tracer.LogError(e);
                        }
                    }
                }
                return true;
            }
            public void Dispose() {
                lock(entry) {
                    if(disposed) {
                        return;
                    }
                    disposed = true;
                    entry.Holders.Remove(this);
                    if(entry.Holders.Count == 0) {
                        entry.Removed = true;
                        owner.entries.TryRemove(new KeyValuePair<string, Entry>(Key, entry));
                    }
                }
            }
        }
    }
}
