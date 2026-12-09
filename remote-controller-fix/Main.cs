using DV.RemoteControls;
using DV.Simulation.Controllers;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;
using UnityModManagerNet;

namespace RemoteControllerFix;

[EnableReloading]
public static class Main
{
	public static bool Enabled = true;
	public static bool Load(UnityModManager.ModEntry modEntry)
	{
		var harmony = new Harmony(modEntry.Info.Id);
		try
		{
			harmony.PatchAll(Assembly.GetExecutingAssembly());
		}
		catch (Exception ex)
		{
			modEntry.Logger.LogException($"Failed to load {modEntry.Info.DisplayName}:", ex);
			harmony.UnpatchAll(modEntry.Info.Id);
			return false;
		}
		modEntry.OnToggle = OnToggle;
		
		return true;
	}

	public static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
	{
		Enabled = value;
		return true;
	}

	[HarmonyPatch(typeof(RemoteControllerModule))]
	public static class RemoteControllerModulePatches
	{
		[HarmonyPatch(nameof(RemoteControllerModule.CalcControlStepSize)), HarmonyPostfix]
		public static void CalcControlStepSizePostfix(ref float __result, OverridableBaseControl control)
		{
			if (!Enabled)
				return;

			if (control == null || !control.IsNotched)
			{
				__result = 0.1f;
				return;
			}
			__result = 1f / (control.NotchCount - 1);
		}

		[HarmonyPatch(nameof(RemoteControllerModule.UpdateThrottle)), HarmonyPostfix]
		public static void UpdateThrottlePostfix(RemoteControllerModule __instance, float factor)
		{
			if (!Enabled)
				return;

			ThrottleControl throttle = __instance.controlsOverrider.Throttle;
			if (throttle == null)
			{
				return;
			}

			throttle.Set(Mathf.Round(throttle.Value / __instance.throttleStepSize) * __instance.throttleStepSize);
		}

		[HarmonyPatch(nameof(RemoteControllerModule.UpdateBrake)), HarmonyPostfix]
		public static void UpdateBrakePostfix(RemoteControllerModule __instance, float factor)
		{
			if (!Enabled)
				return;

			if (__instance.car.brakeSystem.selfLappingController)
			{
				BrakeControl brake = __instance.controlsOverrider.Brake;
				if (brake == null)
				{
					return;
				}

				brake.Set(Mathf.Round(brake.Value / __instance.brakeStepSize) * __instance.brakeStepSize);
			}
		}

		[HarmonyPatch(nameof(RemoteControllerModule.UpdateIndependentBrake)), HarmonyPostfix]
		public static void UpdateIndependentBrakePostfix(RemoteControllerModule __instance, float factor)
		{
			if (!Enabled)
				return;

			IndependentBrakeControl indBrake = __instance.controlsOverrider.IndependentBrake;
			if (indBrake == null)
			{
				return;
			}

			indBrake.Set(Mathf.Round(indBrake.Value / __instance.indBrakeStepSize) * __instance.indBrakeStepSize);
		}
	}
}
