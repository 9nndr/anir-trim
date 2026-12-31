using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace AnirTrim
{
    public enum Risk
    {
        Low,
        Medium,
        High
    }

    public enum Kind
    {
        Reg,
        Svc,
        Task,
        Appx,
        Cmd,
        Internal,
        Info
    }

    /// <summary>One registry value that an item writes.</summary>
    public class RegVal
    {
        public RegistryHive Hive;
        public string Path;
        public string Name;
        public object Value;
        public RegistryValueKind ValueKind;

        public RegVal(RegistryHive hive, string path, string name, object value, RegistryValueKind kind)
        {
            Hive = hive;
            Path = path;
            Name = name;
            Value = value;
            ValueKind = kind;
        }

        public static RegVal HKLM(string path, string name, object value, RegistryValueKind kind)
        {
            return new RegVal(RegistryHive.LocalMachine, path, name, value, kind);
        }

        public static RegVal HKCU(string path, string name, object value, RegistryValueKind kind)
        {
            return new RegVal(RegistryHive.CurrentUser, path, name, value, kind);
        }

        public static RegVal Dword(RegistryHive hive, string path, string name, int value)
        {
            return new RegVal(hive, path, name, value, RegistryValueKind.DWord);
        }
    }

    /// <summary>One row in the list: a thing the tool can change, or a thing it deliberately leaves alone.</summary>
    public class Tweak
    {
        public string Id = "";
        public string Group = "";
        public string Title = "";

        /// <summary>What this thing is, in one line.</summary>
        public string What = "";

        /// <summary>What changes for him if it is removed or changed.</summary>
        public string Effect = "";

        public Risk Risk = Risk.Low;

        /// <summary>False means: this change cannot be put back automatically.</summary>
        public bool Undoable = true;

        /// <summary>How undo works, or why it does not.</summary>
        public string UndoNote = "Undo puts the old setting back.";

        /// <summary>Ticked by "Select recommended".</summary>
        public bool DefaultOn;

        public Kind Kind = Kind.Info;

        public List<RegVal> Values = new List<RegVal>();

        // Service
        public string ServiceName = "";
        public string ServiceStart = "Disabled";

        // Scheduled tasks (full paths: \Microsoft\Windows\...\Name)
        public List<string> Tasks = new List<string>();

        // Appx
        public string AppxPattern = "";
        public string AppxStoreHint = "";

        // Command
        public string Exe = "";
        public string Args = "";

        /// <summary>Extra line shown in the details pane, e.g. "sign out to apply".</summary>
        public string Note = "";

        /// <summary>False when the PC does not have this thing at all.</summary>
        public bool Available = true;
        public string NotAvailable = "";

        /// <summary>True when the change is already in place on this PC.</summary>
        public bool Applied;

        /// <summary>Optional extra availability test, run before the generic one.</summary>
        public Func<bool> AvailableIf;

        public bool IsAppx
        {
            get { return Kind == Kind.Appx; }
        }
    }
}
