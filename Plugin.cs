//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using SPTushonka.Reflection.Patching;
using StencilShadows5 = RenderStackStructure.StencilShadowsStructure.StencilShadows;
using StencilShadow5 = RenderStackStructure.StencilShadowsStructure.SceneObjects.StencilShadow;

namespace SevenBoldPencil.BrighterInteriors;

[BepInPlugin("7Bpencil.BrighterInteriors", "7Bpencil.BrighterInteriors", "1.1.2")]
public class Plugin : BasePlugin
{
    public static Plugin Instance;
    public ConfigEntry<float> ShadowOpacity;
    public Dictionary<StencilShadow5, Color> Shadows = new();

    public override void Load()
    {
        Instance = this;
        ShadowOpacity = Config.Bind<float>("Main", "Shadow Opacity", 0.85f, new ConfigDescription("0 is disabled, 1 is original", new AcceptableValueRange<float>(0f, 1f)));
        ShadowOpacity.SettingChanged += (_, _) =>
        {
            foreach (var (shadow, originalAmbient) in Shadows)
            {
                shadow.Ambient = originalAmbient * ShadowOpacity.Value;
            }
        };
        new Patch_StencilShadows_Register().Enable();
        new Patch_StencilShadows_Unregister().Enable();
        new Patch_StencilShadows_Dispose().Enable();
    }
}

public class Patch_StencilShadows_Register : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(StencilShadows5), nameof(StencilShadows5.Register), [typeof(StencilShadow5)]);
    }

    [PatchPostfix]
    public static void Postfix(StencilShadow5 shadow)
    {
        if (Plugin.Instance.Shadows.TryAdd(shadow, shadow.Ambient))
        {
            shadow.Ambient *= Plugin.Instance.ShadowOpacity.Value;
        }
    }
}

public class Patch_StencilShadows_Unregister : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(StencilShadows5), nameof(StencilShadows5.Unregister), [typeof(StencilShadow5)]);
    }

    [PatchPostfix]
    public static void Postfix(StencilShadow5 shadow)
    {
        if (Plugin.Instance.Shadows.Remove(shadow, out var originalAmbient))
        {
            shadow.Ambient = originalAmbient;
        }
    }
}

public class Patch_StencilShadows_Dispose : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(StencilShadows5), nameof(StencilShadows5.Dispose));
    }

    [PatchPrefix]
    public static void Prefix(StencilShadows5 __instance)
    {
        foreach (var shadow in __instance._shadows._items)
        {
            if (Plugin.Instance.Shadows.Remove(shadow, out var originalAmbient))
            {
                shadow.Ambient = originalAmbient;
            }
        }
    }
}
