//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using BepInEx;
using BepInEx.Configuration;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using SPT.Reflection.Patching;

namespace SevenBoldPencil.BrighterInteriors;

[BepInPlugin("7Bpencil.BrighterInteriors", "7Bpencil.BrighterInteriors", "1.1.2")]
public class Plugin : BaseUnityPlugin
{
    public static Plugin Instance;
    public ConfigEntry<float> ShadowOpacity;
    public Dictionary<StencilShadow, Color> Shadows = new();

    private void Awake()
    {
        Instance = this;
        ShadowOpacity = Config.Bind<float>("Main", "Shadow Opacity", 0.75f, new ConfigDescription("0 is disabled, 1 is original", new AcceptableValueRange<float>(0f, 1f)));
        ShadowOpacity.SettingChanged += (_, _) =>
        {
            foreach (var (shadow, originalAmbient) in Shadows)
            {
                shadow.Ambient = originalAmbient * ShadowOpacity.Value;
            }
        };
        new Patch_AmbientLight_AddStencilShadow().Enable();
        new Patch_AmbientLight_RemoveStencilShadow().Enable();
    }
}

public class Patch_AmbientLight_AddStencilShadow : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(AmbientLight), nameof(AmbientLight.AddStencilShadow));
    }

    [PatchPostfix]
    public static void Postfix(StencilShadow shadow)
    {
        if (Plugin.Instance.Shadows.TryAdd(shadow, shadow.Ambient))
        {
            shadow.Ambient *= Plugin.Instance.ShadowOpacity.Value;
        }
    }
}

public class Patch_AmbientLight_RemoveStencilShadow : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(AmbientLight), nameof(AmbientLight.RemoveStencilShadow));
    }

    [PatchPostfix]
    public static void Postfix(StencilShadow shadow)
    {
        if (Plugin.Instance.Shadows.Remove(shadow, out var originalAmbient))
        {
            shadow.Ambient = originalAmbient;
        }
    }
}
