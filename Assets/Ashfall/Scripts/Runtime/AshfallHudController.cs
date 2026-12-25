using System;
using System.Collections.Generic;
using Ashfall.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Ashfall.Runtime
{
    /// <summary>
    /// Responsive Unity uGUI HUD built entirely at runtime using LegacyRuntime.ttf
    /// (zero TextMeshPro import popup risk, mobile-friendly ScaleWithScreenSize).
    /// </summary>
    public class AshfallHudController : MonoBehaviour
    {
        public AshfallGameController gameController;

        private Font _font;
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Text _clockText;
        private Text _tetherText;
        private Image _tetherFill;
        private Text _infText;
        private Text _waveText;
        private Text _toastText;
        private Image _vignetteTop;
        private Image _vignetteBottom;
        private GameObject _disruptorPill;
        private Text _disruptorText;

        private GameObject _inspectorPanel;
        private Text _inspectorTitle;
        private Text _inspectorBody;
        private bool _showChronicle;

        private GameObject _crossroadModal;
        private Text _crTitle;
        private Text _crPrompt;
        private Text _crBtnALabel;
        private Text _crBtnBLabel;

        private readonly List<RectTransform> _bubblePool = new List<RectTransform>();
        private readonly List<Text> _bubbleTexts = new List<Text>();

        private void Awake()
        {
            if (gameController == null) gameController = UnityEngine.Object.FindFirstObjectByType<AshfallGameController>();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("AshfallHudCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            // Low-tether red vignette borders
            _vignetteTop = CreatePanel("VigTop", _canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -10f), new Vector2(0f, 20f), new Color(0.88f, 0.14f, 0.14f, 0f));
            _vignetteBottom = CreatePanel("VigBot", _canvasRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(0f, 20f), new Color(0.88f, 0.14f, 0.14f, 0f));
            _vignetteTop.raycastTarget = false;
            _vignetteBottom.raycastTarget = false;

            // Top bar
            Image topBar = CreatePanel("TopBar", _canvasRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -26f), new Vector2(0f, 52f), new Color(0.08f, 0.10f, 0.13f, 0.88f));
            RectTransform topRt = topBar.rectTransform;

            _clockText = CreateText("ClockText", topRt, "Day 1 - 06:00 AM", 15, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(115f, 0f), new Vector2(210f, 36f), Color.white);
            CreateButton(topRt, "||", new Vector2(246f, 0f), new Vector2(36f, 32f), new Color(0.22f, 0.26f, 0.32f), () => { if (gameController != null) gameController.TogglePause(); }, true);
            CreateButton(topRt, "1x", new Vector2(288f, 0f), new Vector2(36f, 32f), new Color(0.22f, 0.26f, 0.32f), () => { if (gameController != null) gameController.SetSimSpeed(1f); }, true);
            CreateButton(topRt, "2x", new Vector2(330f, 0f), new Vector2(36f, 32f), new Color(0.22f, 0.26f, 0.32f), () => { if (gameController != null) gameController.SetSimSpeed(2f); }, true);
            CreateButton(topRt, "4x", new Vector2(372f, 0f), new Vector2(36f, 32f), new Color(0.22f, 0.26f, 0.32f), () => { if (gameController != null) gameController.SetSimSpeed(4f); }, true);

            // Tether meter
            Image tetherBg = CreatePanel("TetherBg", topRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-120f, 0f), new Vector2(150f, 26f), new Color(0.16f, 0.19f, 0.23f, 1f));
            _tetherFill = CreatePanel("TetherFill", tetherBg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.20f, 0.80f, 0.72f, 0.95f));
            _tetherText = CreateText("TetherText", tetherBg.rectTransform, "Tether 100%", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146f, 24f), Color.white);

            _infText = CreateText("InfText", topRt, "Inf: 6", 14, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(72f, 30f), new Color(1f, 0.84f, 0.34f));
            _waveText = CreateText("WaveText", topRt, "Wave D20", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(88f, 0f), new Vector2(96f, 30f), new Color(0.96f, 0.60f, 0.34f));

            // Scenario switchers (top right)
            CreateButton(topRt, "Zombies", new Vector2(-300f, 0f), new Vector2(74f, 30f), new Color(0.24f, 0.38f, 0.28f), () => { if (gameController != null) gameController.StartNewRun("zombies"); }, false);
            CreateButton(topRt, "Monsters", new Vector2(-220f, 0f), new Vector2(76f, 30f), new Color(0.36f, 0.22f, 0.44f), () => { if (gameController != null) gameController.StartNewRun("monsters"); }, false);
            CreateButton(topRt, "Disasters", new Vector2(-138f, 0f), new Vector2(78f, 30f), new Color(0.46f, 0.34f, 0.22f), () => { if (gameController != null) gameController.StartNewRun("disasters"); }, false);
            CreateButton(topRt, "Aliens", new Vector2(-56f, 0f), new Vector2(72f, 30f), new Color(0.16f, 0.42f, 0.48f), () => { if (gameController != null) gameController.StartNewRun("aliens"); }, false);

            // Top-right Disruptor alert pill (safely below top bar)
            Image disImg = CreatePanel("DisruptorPill", _canvasRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-135f, -74f), new Vector2(246f, 30f), new Color(0.45f, 0.12f, 0.18f, 0.92f));
            _disruptorPill = disImg.gameObject;
            _disruptorText = CreateText("DisruptorText", disImg.rectTransform, "Disruptor", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236f, 26f), new Color(1f, 0.86f, 0.86f));
            _disruptorPill.SetActive(false);

            // Toast notification
            _toastText = CreateText("ToastText", _canvasRect, "", 14, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(620f, 30f), new Color(1f, 0.92f, 0.62f));

            // Collapsible left inspector card
            Image insp = CreatePanel("InspectorPanel", _canvasRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 152f), new Vector2(280f, 198f), new Color(0.08f, 0.10f, 0.13f, 0.88f));
            _inspectorPanel = insp.gameObject;
            _inspectorTitle = CreateText("InspTitle", insp.rectTransform, "Hero", 15, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-24f, -20f), new Vector2(204f, 28f), new Color(1f, 0.84f, 0.36f));
            CreateButton(insp.rectTransform, "Log", new Vector2(106f, 76f), new Vector2(46f, 26f), new Color(0.22f, 0.28f, 0.34f), () => { _showChronicle = !_showChronicle; }, false, true);
            _inspectorBody = CreateText("InspBody", insp.rectTransform, "", 12, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(258f, 154f), new Color(0.88f, 0.91f, 0.94f));

            // Bottom Watcher Powers + QA Dock
            Image dock = CreatePanel("BottomDock", _canvasRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(980f, 44f), new Color(0.08f, 0.10f, 0.13f, 0.90f));
            RectTransform dRt = dock.rectTransform;
            string[] powIds = { "cache", "beacon", "power", "warning", "decoy", "stabilize" };
            string[] powLabels = { "Cache 3", "Beacon 2", "Power 3", "Warn 2", "Decoy 2", "Stabilize 4" };
            for (int i = 0; i < powIds.Length; i++)
            {
                string captured = powIds[i];
                Color bc = captured == "stabilize" ? new Color(0.16f, 0.48f, 0.46f) : new Color(0.22f, 0.28f, 0.36f);
                CreateCenterButton(dRt, powLabels[i], new Vector2(-415f + i * 98f, 0f), new Vector2(92f, 32f), bc, () => { if (gameController != null) gameController.CastWatcherPower(captured); });
            }
            CreateCenterButton(dRt, "+Raid", new Vector2(190f, 0f), new Vector2(72f, 32f), new Color(0.52f, 0.20f, 0.20f), () => { if (gameController != null) gameController.SpawnDemoRaid(); });
            CreateCenterButton(dRt, "Ragdoll", new Vector2(270f, 0f), new Vector2(74f, 32f), new Color(0.46f, 0.28f, 0.18f), () => { if (gameController != null) gameController.TriggerDemoRagdoll(); });
            CreateCenterButton(dRt, "Choice", new Vector2(350f, 0f), new Vector2(72f, 32f), new Color(0.36f, 0.24f, 0.50f), () => { if (gameController != null) gameController.TriggerDemoCrossroad(); });
            CreateCenterButton(dRt, "Save", new Vector2(430f, 0f), new Vector2(68f, 32f), new Color(0.22f, 0.38f, 0.28f), () => { if (gameController != null) gameController.SaveGame(); });

            // Speech bubble pool (6 max non-overlapping)
            for (int i = 0; i < 6; i++)
            {
                Image bg = CreatePanel("Bubble_" + i, _canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236f, 44f), new Color(0.06f, 0.08f, 0.11f, 0.88f));
                bg.raycastTarget = false;
                Text t = CreateText("Txt", bg.rectTransform, "", 11, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(224f, 38f), Color.white);
                t.raycastTarget = false;
                bg.gameObject.SetActive(false);
                _bubblePool.Add(bg.rectTransform);
                _bubbleTexts.Add(t);
            }

            // Chapter 2 Moral Crossroad modal
            Image cr = CreatePanel("CrossroadModal", _canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 250f), new Color(0.07f, 0.09f, 0.12f, 0.96f));
            _crossroadModal = cr.gameObject;
            _crTitle = CreateText("CrTitle", cr.rectTransform, "MORAL CROSSROAD", 17, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(490f, 32f), new Color(1f, 0.78f, 0.26f));
            _crPrompt = CreateText("CrPrompt", cr.rectTransform, "", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 28f), new Vector2(490f, 78f), Color.white);
            Button ba = CreateCenterButton(cr.rectTransform, "Option A", new Vector2(0f, -38f), new Vector2(476f, 44f), new Color(0.16f, 0.38f, 0.34f), () => { if (gameController != null) gameController.ResolveCrossroad("A"); });
            Button bb = CreateCenterButton(cr.rectTransform, "Option B", new Vector2(0f, -92f), new Vector2(476f, 44f), new Color(0.42f, 0.22f, 0.22f), () => { if (gameController != null) gameController.ResolveCrossroad("B"); });
            _crBtnALabel = ba.GetComponentInChildren<Text>();
            _crBtnBLabel = bb.GetComponentInChildren<Text>();
            _crossroadModal.SetActive(false);
        }

        private void Update()
        {
            if (gameController == null || gameController.World == null) return;
            WorldState w = gameController.World;
            TownNode node = gameController.GetActiveNode();

            _clockText.text = "D" + w.Day + " - " + GameData.FormatGameClock(w.GameMinutes) + (w.Paused ? " [PAUSED]" : "");
            int tPct = Mathf.RoundToInt(w.Tether);
            _tetherText.text = "Tether " + tPct + "%";
            _tetherFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(w.Tether / Mathf.Max(1f, w.TetherMax)), 1f);
            _tetherFill.color = w.Tether < 35f ? new Color(0.92f, 0.22f, 0.22f) : new Color(0.20f, 0.80f, 0.72f);
            float vigAlpha = w.Tether < 35f ? (0.28f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.28f) : 0f;
            _vignetteTop.color = new Color(0.88f, 0.14f, 0.14f, vigAlpha);
            _vignetteBottom.color = new Color(0.88f, 0.14f, 0.14f, vigAlpha);

            _infText.text = "Inf: " + w.Influence;
            _waveText.text = "Wave D" + w.NextWaveDay;
            _toastText.text = gameController.ToastTimer > 0f ? gameController.LastToast : "";

            if (node != null && node.Disruptor != null && node.Disruptor.Hp > 0f)
            {
                _disruptorPill.SetActive(true);
                _disruptorText.text = node.Disruptor.ShortLabel + "  " + Mathf.CeilToInt(node.Disruptor.Hp) + "/" + Mathf.CeilToInt(node.Disruptor.MaxHp);
            }
            else
            {
                _disruptorPill.SetActive(false);
            }

            UpdateInspector(w, node);
            UpdateCrossroadModal(w);
            UpdateSpeechBubbles(w, node);
        }

        private void UpdateInspector(WorldState w, TownNode node)
        {
            if (_showChronicle)
            {
                _inspectorTitle.text = "Chronicle (" + w.Scenario.Category + ")";
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < Mathf.Min(6, w.Chronicle.Count); i++)
                {
                    sb.Append("D").Append(w.Chronicle[i].Day).Append(": ").Append(w.Chronicle[i].Text).Append("\n");
                }
                _inspectorBody.text = sb.ToString();
                return;
            }

            Person p = w.GetPerson(w.SelectedPersonId) ?? w.GetHero();
            if (p == null) return;
            _inspectorTitle.text = p.ShortName + (p.IsHero ? " [HERO]" : "");
            string goalLine = "";
            if (p.IsHero && p.OriginGoal != null)
            {
                goalLine = "Ambition: " + p.OriginGoal.Title + " (" + p.OriginGoal.Stage + "/" + p.OriginGoal.Stages.Count + ")";
            }
            else if (p.PersonalQuest != null)
            {
                goalLine = "[" + p.PersonalQuest.Alignment + "] " + p.PersonalQuest.Title + (p.PersonalQuest.Mutated ? " (Traumatized)" : "");
            }
            _inspectorBody.text =
                p.Role + " - " + p.PersonalityId + " - " + p.Mood + "\n" +
                "Town: " + (node != null ? node.Name : "-") + " (" + (node != null ? node.Settlement.TotalBuilt() : 0) + " built)\n" +
                "HP " + Mathf.RoundToInt(p.Health) + " | Hunger " + Mathf.RoundToInt(p.Hunger) + " | Morale " + Mathf.RoundToInt(p.Morale) + "\n" +
                "Food " + p.Food + " | Meds " + p.Meds + " | Scrap " + p.Scrap + " | Gear Lv" + p.Gear + "\n" +
                "Doing: " + p.ActivityLabel + "\n" +
                goalLine;
        }

        private void UpdateCrossroadModal(WorldState w)
        {
            if (w.PendingCrossroad == null)
            {
                _crossroadModal.SetActive(false);
                return;
            }
            _crossroadModal.SetActive(true);
            _crTitle.text = "CHAPTER 2 CROSSROAD: " + w.PendingCrossroad.Title;
            _crPrompt.text = w.PendingCrossroad.Prompt;
            _crBtnALabel.text = w.PendingCrossroad.OptionA.Label + "  (" + w.PendingCrossroad.OptionA.Desc + ")";
            _crBtnBLabel.text = w.PendingCrossroad.OptionB.Label + "  (" + w.PendingCrossroad.OptionB.Desc + ")";
        }

        private void UpdateSpeechBubbles(WorldState w, TownNode node)
        {
            for (int i = 0; i < _bubblePool.Count; i++) _bubblePool[i].gameObject.SetActive(false);
            if (gameController.cameraRig == null || node == null) return;
            Camera cam = gameController.cameraRig.CameraRef;
            if (cam.orthographicSize > 26f) return; // minimize cleanly when zoomed far out

            var placed = new List<Rect>();
            int slot = 0;
            for (int i = 0; i < w.ActiveChats.Count && slot < _bubblePool.Count; i++)
            {
                ActiveChat c = w.ActiveChats[i];
                if (c.NodeId != node.Id || c.TurnIdx < 0 || c.TurnIdx >= c.Turns.Count) continue;
                ChatTurn t = c.Turns[c.TurnIdx];
                Person sp = w.GetPerson(t.SpeakerId);
                if (sp == null) continue;
                if (PlaceBubble(slot, cam, sp.Pose.X, 2.3f, sp.Pose.Z, sp.ShortName + ": " + t.Text, placed)) slot++;
            }
            for (int i = 0; i < w.SoloBubbles.Count && slot < _bubblePool.Count; i++)
            {
                SoloBubble sb = w.SoloBubbles[i];
                if (sb.NodeId != node.Id) continue;
                Person sp = w.GetPerson(sb.SpeakerId);
                if (sp == null) continue;
                if (PlaceBubble(slot, cam, sp.Pose.X, 2.3f, sp.Pose.Z, sp.ShortName + ": " + sb.Text, placed)) slot++;
            }
        }

        private bool PlaceBubble(int slot, Camera cam, float wx, float wy, float wz, string text, List<Rect> placed)
        {
            Vector3 screen = cam.WorldToScreenPoint(new Vector3(wx, wy, wz));
            if (screen.z < 0f) return false;
            Vector2 canvasSize = _canvasRect.rect.size;
            float baseX = (screen.x / Mathf.Max(1f, Screen.width) - 0.5f) * canvasSize.x;
            float baseY = (screen.y / Mathf.Max(1f, Screen.height) - 0.5f) * canvasSize.y;
            Vector2[] offsets = { Vector2.zero, new Vector2(0f, 50f), new Vector2(0f, -50f), new Vector2(130f, 24f), new Vector2(-130f, 24f), new Vector2(0f, 96f) };

            float halfW = canvasSize.x * 0.5f - 126f;
            float minY = -canvasSize.y * 0.5f + 92f;
            float maxY = canvasSize.y * 0.5f - 82f;

            Vector2 chosen = new Vector2(Mathf.Clamp(baseX, -halfW, halfW), Mathf.Clamp(baseY, minY, maxY));
            for (int oi = 0; oi < offsets.Length; oi++)
            {
                Vector2 cand = new Vector2(Mathf.Clamp(baseX + offsets[oi].x, -halfW, halfW), Mathf.Clamp(baseY + offsets[oi].y, minY, maxY));
                var rect = new Rect(cand.x - 118f, cand.y - 22f, 236f, 44f);
                bool overlap = false;
                for (int k = 0; k < placed.Count; k++)
                {
                    if (placed[k].Overlaps(rect)) { overlap = true; break; }
                }
                if (!overlap) { chosen = cand; placed.Add(rect); break; }
            }

            _bubblePool[slot].anchoredPosition = chosen;
            _bubbleTexts[slot].text = text.Length > 72 ? text.Substring(0, 69) + "..." : text;
            _bubblePool[slot].gameObject.SetActive(true);
            return true;
        }

        private Image CreatePanel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return img;
        }

        private Text CreateText(string name, RectTransform parent, string content, int size, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 dims, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = content;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            return t;
        }

        private Button CreateButton(RectTransform parent, string label, Vector2 pos, Vector2 size, Color bg, Action onClick, bool anchorLeft, bool anchorCenter = false)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { if (onClick != null) onClick(); });
            RectTransform rt = img.rectTransform;
            Vector2 anc = anchorCenter ? new Vector2(0.5f, 0.5f) : (anchorLeft ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f));
            rt.anchorMin = anc;
            rt.anchorMax = anc;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            CreateText("Label", rt, label, 12, TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Color.white);
            return btn;
        }

        private Button CreateCenterButton(RectTransform parent, string label, Vector2 pos, Vector2 size, Color bg, Action onClick)
        {
            return CreateButton(parent, label, pos, size, bg, onClick, false, true);
        }
    }
}
