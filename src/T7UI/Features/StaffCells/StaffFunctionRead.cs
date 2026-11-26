// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Features.StaffCells;

/// <summary>What a text binding's visual function says about itself: target GUID, config object and arguments.</summary>
internal readonly struct StaffFunctionRead
{
    internal StaffFunctionRead(string? guid, IntPtr config, bool argumentsRead, int argumentCount, string? collectionGuid, string? bindingPath)
    {
        Guid = guid;
        Config = config;
        ArgumentsRead = argumentsRead;
        ArgumentCount = argumentCount;
        CollectionGuid = collectionGuid;
        BindingPath = bindingPath;
    }

    /// <summary>The visual function's asset GUID, or null when the binding has no function.</summary>
    internal string? Guid { get; }

    /// <summary>The function config object's native pointer, for the shared-config fact.</summary>
    internal IntPtr Config { get; }

    /// <summary>True when the argument list could be read at all.</summary>
    internal bool ArgumentsRead { get; }

    internal int ArgumentCount { get; }

    /// <summary>The GUID of the first data collection argument, or null.</summary>
    internal string? CollectionGuid { get; }

    /// <summary>The path of the first binding path argument (the function's Binding input), or null.</summary>
    internal string? BindingPath { get; }
}
