// SPDX-License-Identifier: GPL-3.0-only
using System.Text;

using BepInEx;

using FM.UI;

using Il2CppInterop.Runtime;

using SI.Bindable;
using SI.Bindable.Reference.Core;

using T7UI.Core;
using T7UI.Guard;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Dev;

/// <summary>
/// Writes every live UI Toolkit panel to BepInEx\T7UI\dumps\dump-yyyyMMdd-HHmmss.txt, one line
/// per element, followed by the property names the game registers for people. For recon only:
/// the files never enter the repository.
/// </summary>
internal static class UiTreeDumper
{
    private static readonly string[] NoClasses = Array.Empty<string>();

    /// <summary>Main thread only. Runs inside SafeHook.RunTool("dump", ...).</summary>
    internal static void DumpAll()
    {
        StringBuilder text = new(1 << 20);
        int elements = 0;
        int panels = 0;
        HashSet<IntPtr> seen = new();

        _ = text.Append("T7UI dump ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
            .Append(" on ").Append(Plugin.Build?.Product ?? BuildId.Unknown).Append('\n');

        // Route 1: the UIDocument scan the other installed plugins use on this game.
        Il2CppSystem.Type documentType = Il2CppType.Of<UIDocument>();
        Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.Object> documents =
            UnityEngine.Object.FindObjectsByType(documentType, FindObjectsSortMode.None);
        _ = text.Append("# route 1: UIDocument objects ").Append(documents.Length).Append('\n');
        foreach (UnityEngine.Object item in documents)
        {
            UIDocument? document = item?.TryCast<UIDocument>();
            VisualElement? root = document?.rootVisualElement;
            if (root is null)
            {
                continue;
            }

            VisualElement top = root.panel?.visualTree ?? root;
            if (!seen.Add(top.Pointer))
            {
                continue;
            }

            panels++;
            _ = text.Append("# panel ").Append(panels).Append(" document ").Append(document!.name).Append('\n');
            elements += Walk(top, 0, text);
        }

        // Route 2: Unity's own list of runtime panels, which also holds panels with no UIDocument.
        Il2CppSystem.Collections.Generic.List<BaseRuntimePanel> runtimePanels = UIElementsRuntimeUtility.GetSortedPlayerPanels();
        int runtimeCount = runtimePanels?.Count ?? 0;
        _ = text.Append("# route 2: runtime panels ").Append(runtimeCount).Append('\n');
        for (int i = 0; i < runtimeCount; i++)
        {
            VisualElement? tree = runtimePanels![i]?.visualTree;
            if (tree is null || !seen.Add(tree.Pointer))
            {
                continue;
            }

            panels++;
            _ = text.Append("# panel ").Append(panels).Append(" runtime panel only\n");
            elements += Walk(tree, 0, text);
        }

        int properties = 0;
        _ = SafeHook.RunTool("dump-props", () => properties = AppendProperties(text));

        string folder = Path.Combine(Paths.BepInExRootPath, "T7UI", "dumps");
        _ = Directory.CreateDirectory(folder);
        string fileName = UiDumpFormat.FileName(DateTime.Now);
        File.WriteAllText(Path.Combine(folder, fileName), text.ToString(), new UTF8Encoding(false));
        Plugin.L.LogInfo($"T7UI dump written: T7UI\\dumps\\{fileName} ({LogText.Count(elements, "element")} in {LogText.Count(panels, "panel")}, {LogText.Count(properties, "property", "properties")})");
    }

    // Depth-first over the full hierarchy (not the content container), as the game builds it.
    private static int Walk(VisualElement element, int depth, StringBuilder text)
    {
        int count = 1;
        VisualElement.Hierarchy hierarchy = element.hierarchy;
        int children = hierarchy.childCount;
        try
        {
            _ = text.Append(UiDumpFormat.Line(depth, TypeName(element), element.name, Classes(element), Text(element), children, Binding(element))).Append('\n');
        }
        catch (Exception ex)
        {
            // One unreadable element must not end the dump; it is marked and the walk goes on.
            _ = text.Append(depth).Append(" !unreadable ").Append(LogText.OneLine(ex.GetType().Name + ": " + ex.Message)).Append('\n');
        }

        for (int i = 0; i < children; i++)
        {
            VisualElement? child = hierarchy[i];
            if (child is not null)
            {
                count += Walk(child, depth + 1, text);
            }
        }

        return count;
    }

    private static string TypeName(VisualElement element)
    {
        return element.GetIl2CppType()?.FullName ?? "?";
    }

    private static string[] Classes(VisualElement element)
    {
        Il2CppSystem.Collections.Generic.List<string>? list = element.GetClassesForIteration();
        if (list is null || list.Count == 0)
        {
            return NoClasses;
        }

        string[] classes = new string[list.Count];
        for (int i = 0; i < classes.Length; i++)
        {
            classes[i] = list[i];
        }

        return classes;
    }

    private static string? Text(VisualElement element)
    {
        return element.TryCast<TextElement>()?.text;
    }

    // SI binding of text and list elements: "direct <path>" or the binding kind for other kinds.
    private static string? Binding(VisualElement element)
    {
        SIText? siText = element.TryCast<SIText>();
        if (siText is not null)
        {
            BindingMethod<SIText> method = siText.m_textBinding;
            return Describe(method.Kind, method.Direct.Path.Path);
        }

        StreamedListView? list = element.TryCast<StreamedListView>();
        if (list is not null)
        {
            BindingMethod<StreamedListView> method = list.m_binding;
            return "list " + Describe(method.Kind, method.Direct.Path.Path);
        }

        return null;
    }

    private static string Describe(BindingMethodKind kind, string? path)
    {
        return string.IsNullOrEmpty(path) ? kind.ToString() : kind + " " + path;
    }

    private static int AppendProperties(StringBuilder text)
    {
        int count = 0;
        count += AppendPropertySet(text, "PersonReference", PersonReference.GetPropertiesInternal, PersonReference.GetPropertyTypeInternal);
        count += AppendPropertySet(text, "IPersonBaseReference", IPersonBaseReference.GetPropertiesInternal, IPersonBaseReference.GetPropertyTypeInternal);
        count += AppendPropertySet(text, "IPlayerReference", IPlayerReference.GetPropertiesInternal, IPlayerReference.GetPropertyTypeInternal);
        count += AppendPropertySet(text, "INonPlayerReference", INonPlayerReference.GetPropertiesInternal, INonPlayerReference.GetPropertyTypeInternal);
        return count;
    }

    private static int AppendPropertySet(
        StringBuilder text,
        string owner,
        Action<Il2CppSystem.Collections.Generic.List<PropertyID>> list,
        Func<uint, BindingKind> kindOf)
    {
        Il2CppSystem.Collections.Generic.List<PropertyID> ids = new();
        list(ids);
        PropertyIdentifierSet names = PropertyIdentifierSet.Instance;
        _ = text.Append("# properties of ").Append(owner).Append(' ').Append(ids.Count).Append('\n');
        for (int i = 0; i < ids.Count; i++)
        {
            uint id = ids[i].id;
            string name = names.GetInfo(id)?.Name ?? "?";
            BindingKind kind = kindOf(id);
            _ = text.Append(owner).Append(' ').Append(id).Append(' ').Append(name)
                .Append(" kind=").Append(kind.Kind)
                .Append(" type=").Append(kind.Type?.FullName ?? "-")
                .Append(kind.IsList ? " list" : string.Empty)
                .Append('\n');
        }

        return ids.Count;
    }
}
