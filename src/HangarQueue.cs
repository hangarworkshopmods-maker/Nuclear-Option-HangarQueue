using System;
using BepInEx;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HangarQueue
{
    [BepInPlugin(Id, "Hangar Queue", "1.0.0")]
    [HarmonyPatch(typeof(AircraftSelectionMenu))]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "local.nuclearoption.hangarqueue";
        private Harmony patches;

        private void Awake()
        {
            patches = new Harmony(Id);
            patches.PatchAll(typeof(Plugin));
        }

        private void OnDestroy()
        {
            if (patches != null) patches.UnpatchSelf();
        }

        // Capture the exact selection the normal Fly button is about to submit.
        [HarmonyPrefix, HarmonyPatch("FlyAircraft")]
        private static bool BeforeFly(AircraftSelectionMenu __instance, GameObject ___noHangarsPanel,
            Airbase ___airbase, Player ___localPlayer, Button ___flyButton)
        {
            if (!___noHangarsPanel || !___airbase || !___localPlayer || !___flyButton) return true;
            var view = ___noHangarsPanel.GetComponent<Waitlist>();
            if (view && view.Busy) return view.Dispatching;
            if (!view)
            {
                view = ___noHangarsPanel.AddComponent<Waitlist>();
                try { view.Build(); }
                catch (Exception e)
                {
                    Debug.LogWarning("[HangarQueue] Native dialog unavailable. " + e.Message);
                    view.enabled = false;
                    return true;
                }
            }
            if (view.enabled) view.Bind(__instance, ___airbase, ___localPlayer, ___flyButton);
            return true;
        }

        // The game releases the preview when changing bases, changing aircraft or leaving.
        [HarmonyPrefix, HarmonyPatch("DestroyPreviewAircraft")]
        private static void LeaveSelection(GameObject ___noHangarsPanel)
        {
            if (___noHangarsPanel && ___noHangarsPanel.activeSelf && ___noHangarsPanel.GetComponent<Waitlist>())
                ___noHangarsPanel.SetActive(false);
        }
    }

    internal sealed class Waitlist : MonoBehaviour
    {
        private enum Mode { Idle, Waiting, Sending }
        private Mode state;
        internal bool Busy { get { return state != Mode.Idle; } }
        internal bool Dispatching { get; private set; }

        private AircraftSelectionMenu menu;
        private Airbase airbase;
        private Player player;
        private AircraftDefinition aircraft;
        private Button fly, ok, queue;
        private Text message, label;
        private RectTransform panel;
        private GameObject shield;
        private Vector2 panelSize, panelPos, textPos, okPos;
        private float spacing, nextCheck;
        private string original;
        private const string Waiting = "Waiting for a free hangar...\nYou will spawn automatically.";

        internal void Build()
        {
            panel = (RectTransform)transform;
            ok = GetComponentInChildren<Button>(true);
            foreach (var t in GetComponentsInChildren<Text>(true))
                if (t.transform.parent == transform) { message = t; break; }
            if (!ok || !message || !ok.GetComponentInChildren<Text>(true))
                throw new InvalidOperationException("Unexpected noHangarsPanel layout");
            original = message.text;
            panelSize = panel.sizeDelta;
            panelPos = panel.anchoredPosition;
            okPos = ((RectTransform)ok.transform).anchoredPosition;
            textPos = message.rectTransform.anchoredPosition;
            spacing = ((RectTransform)ok.transform).rect.height + 16f;

            queue = Instantiate(ok, transform, false);
            queue.name = "HangarQueue";
            // The original button has a serialized SetActive(false) event.
            queue.onClick = new Button.ButtonClickedEvent();
            queue.onClick.AddListener(Toggle);
            label = queue.GetComponentInChildren<Text>(true);
            ((RectTransform)queue.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 320f);

            // Catch clicks on the loadout behind the dialog only during an active wait.
            shield = new GameObject("HangarQueueShield", typeof(RectTransform), typeof(Image));
            shield.layer = gameObject.layer;
            shield.transform.SetParent(transform, false);
            shield.transform.SetAsFirstSibling();
            shield.GetComponent<Image>().color = new Color(0, 0, 0, .23f);
            shield.SetActive(false);
            Layout(false);
        }

        internal void Bind(AircraftSelectionMenu selection, Airbase field, Player owner, Button button)
        {
            menu = selection;
            airbase = field;
            aircraft = menu.GetSelectedType();
            player = owner;
            fly = button;
        }

        private void Layout(bool waiting)
        {
            // Extend only the lower edge so the native text and OK keep their positions.
            Vector2 extra = waiting ? Vector2.zero : Vector2.up * spacing;
            panel.sizeDelta = panelSize + extra;
            panel.anchoredPosition = panelPos - extra * .5f;
            message.rectTransform.anchoredPosition = textPos + extra * .5f;
            ((RectTransform)ok.transform).anchoredPosition = okPos + extra * .5f;
            ((RectTransform)queue.transform).anchoredPosition = okPos - extra * .5f;
            ok.gameObject.SetActive(!waiting);
            queue.interactable = true;
            label.text = waiting ? "Cancel wait" : "Join waitlist";
            message.text = waiting ? Waiting : original;
            shield.SetActive(waiting);
            if (waiting)
            {
                ((RectTransform)shield.transform).sizeDelta = ((RectTransform)panel.parent).rect.size * 2f;
                panel.SetAsLastSibling();
                queue.Select();
            }
        }

        private void OnDisable()
        {
            if (!queue || !message || !shield || !ok) return;
            state = Mode.Idle;
            Layout(false);
        }

        private bool SameSelection()
        {
            return menu && menu.isActiveAndEnabled && airbase && !airbase.disabled && player &&
                player.HQ && airbase.CurrentHQ == player.HQ && aircraft && menu.GetSelectedType() == aircraft &&
                fly && Spawner.i && !player.Aircraft;
        }

        private void Toggle()
        {
            if (state == Mode.Sending) return;
            if (Busy || !SameSelection() || !fly.IsInteractable() || player.AircraftSpawnPending)
            {
                gameObject.SetActive(false);
                return;
            }
            state = Mode.Waiting;
            Layout(true);
            nextCheck = Time.unscaledTime;
        }

        // LateUpdate lets a cancel click win on the same frame a hangar becomes free.
        private void LateUpdate()
        {
            if (!Busy || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + .2f;
            if (!SameSelection()) { gameObject.SetActive(false); return; }
            if (player.AircraftSpawnPending) return;

            if (state == Mode.Sending)
            {
                // A successful Fly closes the selection. If another player took the
                // last bay, wait for the next opening. Never loop on a different refusal.
                if (airbase.CanSpawnAircraft(aircraft))
                {
                    state = Mode.Idle;
                    Layout(false);
                    message.text = "Spawn declined. Please check your selection.";
                    queue.interactable = false;
                    return;
                }
                state = Mode.Waiting;
                message.text = Waiting;
                queue.interactable = true;
            }
            if (!fly.IsInteractable()) { gameObject.SetActive(false); return; }
            if (!airbase.CanSpawnAircraft(aircraft)) return;

            state = Mode.Sending;
            nextCheck = Time.unscaledTime + .6f;
            queue.interactable = false;
            message.text = "Requesting spawn...";
            Dispatching = true;
            try { menu.FlyAircraft(); }
            finally { Dispatching = false; }
        }
    }
}
