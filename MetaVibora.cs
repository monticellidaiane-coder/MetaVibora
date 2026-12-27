using System.Collections.Generic;
using AmongUs.GameOptions;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace MetaViboraMod;

[BepInPlugin("niccolas.metavibora", "MetaVibora", "0.1.0")]
public class Plugin : BasePlugin
{
    public static bool Ativo;
    // id da vitima -> hora da morte
    public static readonly Dictionary<byte, float> Derretendo = new();
    public const float Duracao = 8f;

    public override void Load()
    {
        new Harmony("niccolas.metavibora").PatchAll();
        Log.LogInfo("MetaVibora carregado");
    }
}

// O host digita /metavibora on ou /metavibora off
[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
public static class ComandoPatch
{
    public static void Postfix(PlayerControl sourcePlayer, string chatText)
    {
        if (sourcePlayer == null || chatText == null || AmongUsClient.Instance == null) return;
        if (sourcePlayer.OwnerId != AmongUsClient.Instance.HostId) return;

        var texto = chatText.Trim().ToLower();
        if (texto == "/metavibora on") Plugin.Ativo = true;
        if (texto == "/metavibora off") Plugin.Ativo = false;
    }
}

// Morte feita por Metamorfo vira morte de MetaVibora
[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
public static class MortePatch
{
    public static void Postfix(PlayerControl __instance, PlayerControl target, MurderResultFlags resultFlags)
    {
        if (!Plugin.Ativo || target == null) return;
        if ((resultFlags & MurderResultFlags.Succeeded) == 0) return;

        var role = __instance.Data?.Role;
        if (role == null || role.Role != RoleTypes.Shapeshifter) return;

        Plugin.Derretendo[target.PlayerId] = Time.time;
    }
}

// Faz o corpo derreter (encolhe, fica verde e some)
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class DerreterPatch
{
    public static void Postfix()
    {
        if (Plugin.Derretendo.Count == 0) return;
        if (ShipStatus.Instance == null || MeetingHud.Instance != null)
        {
            Plugin.Derretendo.Clear();
            return;
        }

        foreach (var corpo in Object.FindObjectsOfType<DeadBody>())
        {
            if (!Plugin.Derretendo.TryGetValue(corpo.ParentId, out var inicio)) continue;

            var p = (Time.time - inicio) / Plugin.Duracao;
            if (p >= 1f)
            {
                Plugin.Derretendo.Remove(corpo.ParentId);
                Object.Destroy(corpo.gameObject);
                continue;
            }

            var cor = Color.Lerp(Color.white, Color.green, p);
            cor.a = 1f - p * 0.7f;
            foreach (var sprite in corpo.GetComponentsInChildren<SpriteRenderer>())
                sprite.color = cor;

            var escala = corpo.transform.localScale;
            escala.y = Mathf.Lerp(0.7f, 0.15f, p);
            corpo.transform.localScale = escala;
        }
    }
}
