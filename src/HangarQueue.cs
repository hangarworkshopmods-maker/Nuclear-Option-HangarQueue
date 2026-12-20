using System;
using BepInEx;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HangarQueue
{
    [BepInPlugin(Id, "Hangar Queue", "1.1.0")]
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

        [HarmonyPostfix, HarmonyPatch("SpawnPreview")]
        private static void Preview(AircraftSelectionMenu __instance, AircraftInventoryMenu ___aircraftInventoryMenu,
            GameObject ___noHangarsPanel, Airbase ___airbase, Player ___localPlayer,
            Button ___flyButton, TMPro.TMP_Text ___loadoutValue)
        {
            if (!___loadoutValue || !___aircraftInventoryMenu || !___noHangarsPanel) return;
            Transform panel = ___loadoutValue.transform;
            while (panel && panel.name != "RightPanel") panel = panel.parent;
            if (!panel) return;
            var control = __instance.GetComponent<Requisition>();
            if (!control) control = __instance.gameObject.AddComponent<Requisition>();
            control.Bind(panel, ___loadoutValue, __instance, ___aircraftInventoryMenu,
                ___noHangarsPanel, ___airbase, ___localPlayer, ___flyButton);
        }

        internal static Waitlist PrepareDialog(GameObject panel)
        {
            var view = panel.GetComponent<Waitlist>();
            if (!view)
            {
                view = panel.AddComponent<Waitlist>();
                try { view.Build(); }
                catch (Exception e)
                {
                    Debug.LogWarning("[HangarQueue] Native dialog unavailable. " + e.Message);
                    view.enabled = false;
                }
            }
            return view.enabled ? view : null;
        }


        // Capture the exact selection the normal Fly button is about to submit.
        [HarmonyPrefix, HarmonyPatch("FlyAircraft")]
        private static bool BeforeFly(AircraftSelectionMenu __instance, GameObject ___noHangarsPanel,
            Airbase ___airbase, Player ___localPlayer, Button ___flyButton)
        {
            if (!___noHangarsPanel || !___airbase || !___localPlayer || !___flyButton) return true;
            var view = ___noHangarsPanel.GetComponent<Waitlist>();
            if (view && view.Busy) return view.Dispatching;
            view = PrepareDialog(___noHangarsPanel);
            if (view) view.Bind(__instance, ___airbase, ___localPlayer, ___flyButton);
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

    // The local inventory is authoritative for the selected request. A preview
    // alone may point at a different aircraft while the menu is being refreshed.
    internal sealed class Requisition : MonoBehaviour
    {
        private static readonly System.Reflection.FieldInfo Selected = AccessTools.Field(typeof(AircraftInventoryMenu), "selectedType");
        private static readonly System.Reflection.FieldInfo Request = AccessTools.Field(typeof(AircraftInventoryMenu), "requestButton");
        private AircraftSelectionMenu menu;
        private AircraftInventoryMenu inventory;
        private Button fly, request, auto;
        private Airbase field;
        private Player owner;
        private GameObject dialog;
        private RectTransform row;

        internal void Bind(Transform panel, TMPro.TMP_Text sample, AircraftSelectionMenu selection,
            AircraftInventoryMenu inv, GameObject popup, Airbase airbase, Player player, Button flyButton)
        {
            menu = selection;
            inventory = inv;
            dialog = popup;
            field = airbase;
            owner = player;
            fly = flyButton;
            request = Request == null ? null : Request.GetValue(inv) as Button;
            if (row && row.parent == panel) return;
            if (row) Destroy(row.gameObject);
            var go = new GameObject("RequisitionAutoSpawn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = panel.gameObject.layer;
            row = (RectTransform)go.transform;
            row.SetParent(panel, false);
            row.anchorMin = Vector2.up;
            row.anchorMax = Vector2.one;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            auto = go.GetComponent<Button>();
            var face = go.GetComponent<Image>();
            face.color = new Color32(32, 113, 62, 242);
            auto.targetGraphic = face;
            var nav = auto.navigation;
            nav.mode = Navigation.Mode.None;
            auto.navigation = nav;
            var colors = auto.colors;
            colors.highlightedColor = new Color(1.35f, 1.45f, 1.35f);
            colors.fadeDuration = .08f;
            auto.colors = colors;
            var caption = new GameObject("Caption", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            caption.layer = go.layer;
            var text = caption.GetComponent<TMPro.TextMeshProUGUI>();
            var rt = text.rectTransform;
            rt.SetParent(row, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6, 2);
            rt.offsetMax = new Vector2(-6, -2);
            text.font = sample.font;
            text.fontSharedMaterial = sample.fontSharedMaterial;
            text.enableAutoSizing = true;
            text.fontSizeMin = 9;
            text.fontSizeMax = 18;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            text.alignment = TMPro.TextAlignmentOptions.Midline;
            text.raycastTarget = false;
            text.text = "Requisition & Auto Spawn";
            auto.onClick.AddListener(StartRequest);
            go.SetActive(false);
        }

        private void OnDisable() { if (row) row.gameObject.SetActive(false); }

        private bool Available()
        {
            if (!menu || !menu.isActiveAndEnabled || !inventory || !request || !request.isActiveAndEnabled ||
                !request.IsInteractable() || !field || field.disabled || !owner || !owner.HQ ||
                owner.HQ != field.CurrentHQ || owner.Aircraft || owner.AircraftSpawnPending ||
                !fly || !dialog || dialog.activeSelf || Selected == null) return false;
            var type = menu.GetSelectedType();
            return type && Selected.GetValue(inventory) as AircraftDefinition == type &&
                menu.CanFlyAircraft(type) && !owner.OwnsAirframe(type, true);
        }

        private void LateUpdate()
        {
            if (!row) return;
            bool show = Available();
            if (row.gameObject.activeSelf != show) row.gameObject.SetActive(show);
            if (!show) return;
            // Stack above any optional loadout controls without referencing their assemblies.
            float y = 4;
            foreach (Transform child in row.parent)
            {
                var other = child as RectTransform;
                if (!other || other == row || !other.gameObject.activeSelf ||
                    other.anchorMin.y != 1 || other.anchorMax.y != 1 || other.offsetMin.y < 0) continue;
                if (other.GetComponent<Button>()) y = Mathf.Max(y, other.offsetMax.y + 4);
            }
            if (row.offsetMin.y != y)
            {
                row.offsetMin = new Vector2(5, y);
                row.offsetMax = new Vector2(-5, y + 38);
            }
        }

        private void StartRequest()
        {
            if (!Available()) return;
            var view = Plugin.PrepareDialog(dialog);
            if (!view || view.Busy) return;
            view.Bind(menu, field, owner, fly);
            view.BeginRequest(inventory);
        }
    }


    internal sealed class Waitlist : MonoBehaviour
    {
        private enum Mode { Idle, Requesting, Waiting, Sending }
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

        private float deadline;
        private bool confirmed, fromRequest;
        private FactionHQ faction;

        internal void BeginRequest(AircraftInventoryMenu inventory)
        {
            if (!SameSelection() || Busy) return;
            gameObject.SetActive(true);
            fromRequest = true;
            confirmed = false;
            state = Mode.Requesting;
            Layout(true);
            label.text = "Cancel auto spawn";
            message.text = "Requesting aircraft...\nKeep this menu open.";
            deadline = Time.unscaledTime + 20f;
            nextCheck = 0f;
            player.onReserveNotice += Notice;
            try { inventory.RequestAirframe(); }
            catch (Exception e)
            {
                Debug.LogWarning("[HangarQueue] Request failed. " + e.Message);
                StopWithMessage("Request failed. Please try again.");
            }
        }

        private void Notice(NuclearOption.ReserveNotice notice)
        {
            if (state != Mode.Requesting || notice.aircraftDefinition != aircraft) return;
            switch (notice.outcome)
            {
                case NuclearOption.ReserveEvent.accepted:
                case NuclearOption.ReserveEvent.acceptedInQueue:
                case NuclearOption.ReserveEvent.rejectedDuplicate:
                    confirmed = true;
                    message.text = "Waiting for a reserve aircraft...\nCancel stops auto spawn only.";
                    break;
                case NuclearOption.ReserveEvent.granted:
                    confirmed = false;
                    deadline = Time.unscaledTime + 15f;
                    break;
                default:
                    StopWithMessage("Requisition declined or cancelled.\nAuto spawn stopped.");
                    break;
            }
        }

        private void StopWithMessage(string reason)
        {
            if (player) player.onReserveNotice -= Notice;
            state = Mode.Idle;
            Layout(false);
            message.text = reason;
            queue.interactable = false;
        }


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
            faction = owner.HQ;
            fromRequest = false;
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
            if (player) player.onReserveNotice -= Notice;
            state = Mode.Idle;
            fromRequest = false;
            if (!queue || !message || !shield || !ok) return;
            state = Mode.Idle;
            Layout(false);
        }

        private bool SameSelection()
        {
            return menu && menu.isActiveAndEnabled && airbase && !airbase.disabled && player &&
                player.HQ && player.HQ == faction && airbase.CurrentHQ == player.HQ && aircraft && menu.GetSelectedType() == aircraft &&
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

            if (state == Mode.Requesting)
            {
                if (!player.PossessesReservedAirframe(aircraft) || !player.OwnsAirframe(aircraft, true))
                {
                    if (!confirmed && Time.unscaledTime >= deadline) StopWithMessage("No confirmation. Auto spawn stopped.");
                    return;
                }
                player.onReserveNotice -= Notice;
                state = Mode.Waiting;
                message.text = Waiting;
                deadline = Time.unscaledTime + 5f;
            }
            if (fromRequest && state == Mode.Waiting && !player.PossessesReservedAirframe(aircraft))
            {
                gameObject.SetActive(false);
                return;
            }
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
            if (!fly.IsInteractable() || !fly.isActiveAndEnabled)
            {
                if (fromRequest && Time.unscaledTime < deadline) return;
                if (fromRequest) StopWithMessage("Check loadout. Auto spawn stopped.");
                else gameObject.SetActive(false);
                return;
            }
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
