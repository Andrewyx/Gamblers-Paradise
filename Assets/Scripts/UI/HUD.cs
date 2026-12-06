using System.Collections.Generic;
using GamblersParadise.Abilities;
using GamblersParadise.Bosses;
using GamblersParadise.Game;
using GamblersParadise.Player;
using GamblersParadise.Rooms;
using UnityEngine;
using UnityEngine.UI;

namespace GamblersParadise.UI
{
    /// <summary>
    /// Placeholder heads-up display built from code: health, XP, chips, ability cooldowns,
    /// interact prompt, floor/room info, boss bar and toasts. Reads the local player each frame.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private struct Toast
        {
            public Text Label;
            public float Until;
        }

        private Text _floorText, _roomText, _healthText, _xpText, _chipsText, _promptText, _downedText, _tarotText;
        private RectTransform _healthFill, _xpFill, _bossFill;
        private GameObject _bossRoot;
        private Text _bossText;
        private RectTransform _toastRoot;
        private readonly List<Toast> _toasts = new List<Toast>();
        private readonly Text[] _abilityText = new Text[2];
        private readonly RectTransform[] _abilityFill = new RectTransform[2];

        private void Awake()
        {
            Canvas canvas = UIFactory.CreateCanvas("HUD Canvas", 10, transform);
            Transform root = canvas.transform;

            // Floor and room info, top-right (FishNet's connect buttons live top-left).
            RectTransform info = UIFactory.Rect("Info", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(560f, 40f));
            _floorText = UIFactory.Label(info, "", 22, TextAnchor.UpperRight, UIFactory.Gold);
            RectTransform roomRect = UIFactory.Rect("Room", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -60f), new Vector2(560f, 80f));
            _roomText = UIFactory.Label(roomRect, "", 20, TextAnchor.UpperRight, Color.white);

            // Health, XP and chips, bottom-left.
            RectTransform health = UIFactory.Rect("Health", root, Vector2.zero, Vector2.zero, new Vector2(24f, 90f), new Vector2(420f, 34f));
            UIFactory.Bar(health, new Color(0f, 0f, 0f, 0.7f), new Color(0.85f, 0.15f, 0.2f), out _healthFill);
            _healthText = UIFactory.Label(health, "", 20, TextAnchor.MiddleCenter, Color.white);

            RectTransform xp = UIFactory.Rect("XP", root, Vector2.zero, Vector2.zero, new Vector2(24f, 64f), new Vector2(420f, 18f));
            UIFactory.Bar(xp, new Color(0f, 0f, 0f, 0.7f), new Color(0.35f, 0.6f, 1f), out _xpFill);
            RectTransform xpLabel = UIFactory.Rect("XPLabel", root, Vector2.zero, Vector2.zero, new Vector2(452f, 56f), new Vector2(200f, 34f));
            _xpText = UIFactory.Label(xpLabel, "", 20, TextAnchor.MiddleLeft, Color.white);

            RectTransform chips = UIFactory.Rect("Chips", root, Vector2.zero, Vector2.zero, new Vector2(24f, 18f), new Vector2(520f, 36f));
            _chipsText = UIFactory.Label(chips, "", 24, TextAnchor.MiddleLeft, UIFactory.Gold);

            // Abilities, bottom-right.
            for (int i = 0; i < 2; i++)
            {
                RectTransform slot = UIFactory.Rect($"Ability{i}", root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-24f - (1 - i) * 150f, 24f), new Vector2(140f, 96f));
                UIFactory.Panel(slot, UIFactory.PanelColor);
                RectTransform cd = UIFactory.Stretch("Cooldown", slot, 0f);
                UIFactory.Panel(cd, new Color(0f, 0f, 0f, 0.65f));
                _abilityFill[i] = cd;
                _abilityText[i] = UIFactory.Label(slot, "", 18, TextAnchor.MiddleCenter, Color.white, 6f);
            }

            // Interaction prompt, below the crosshair.
            RectTransform prompt = UIFactory.Rect("Prompt", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 200f));
            _promptText = UIFactory.Label(prompt, "", 24, TextAnchor.UpperCenter, Color.white);

            // Pending tarot readings, bottom-centre: the menu only opens when the player asks.
            RectTransform tarot = UIFactory.Rect("Tarot", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(700f, 44f));
            _tarotText = UIFactory.Label(tarot, "", 28, TextAnchor.MiddleCenter, UIFactory.Gold);

            RectTransform downed = UIFactory.Rect("Downed", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 80f));
            _downedText = UIFactory.Label(downed, "", 40, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.35f));

            // Boss bar, top-centre (narrow enough to clear the corner panels).
            RectTransform boss = UIFactory.Rect("Boss", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(700f, 28f));
            UIFactory.Bar(boss, new Color(0f, 0f, 0f, 0.75f), new Color(0.75f, 0.1f, 0.55f), out _bossFill);
            RectTransform bossLabel = UIFactory.Rect("BossLabel", boss, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(700f, 36f));
            _bossText = UIFactory.Label(bossLabel, "", 26, TextAnchor.LowerCenter, UIFactory.Gold);
            _bossRoot = boss.gameObject;
            _bossRoot.SetActive(false);

            // Toasts, upper-middle.
            _toastRoot = UIFactory.Rect("Toasts", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1000f, 300f));
            var layout = _toastRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 4f;

            Toasts.Shown += AddToast;
        }

        private void OnDestroy() => Toasts.Shown -= AddToast;

        private void AddToast(string message, float seconds)
        {
            RectTransform rt = UIFactory.Rect("Toast", _toastRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 40f));
            Text label = UIFactory.Label(rt, message, 28, TextAnchor.MiddleCenter, Color.white);
            _toasts.Add(new Toast { Label = label, Until = Time.time + seconds });
            while (_toasts.Count > 4)
            {
                Destroy(_toasts[0].Label.transform.parent.gameObject);
                _toasts.RemoveAt(0);
            }
        }

        private void Update()
        {
            UpdateToasts();
            UpdateFloorInfo();
            UpdateBoss();

            PlayerCharacter player = PlayerCharacter.Local;
            bool hasPlayer = player != null;
            _healthFill.parent.gameObject.SetActive(hasPlayer);
            if (!hasPlayer)
            {
                _promptText.text = _xpText.text = _chipsText.text = _healthText.text = _downedText.text = _tarotText.text = "";
                return;
            }

            UIFactory.SetFill(_healthFill, player.Health.Fraction);
            _healthText.text = $"{Mathf.CeilToInt(player.Health.Current)} / {Mathf.CeilToInt(player.Health.Max)}";

            PlayerProgression progression = player.Progression;
            UIFactory.SetFill(_xpFill, progression.Xp / Mathf.Max(1f, progression.XpToNextLevel));
            _xpText.text = $"Lv {progression.Level}";
            _chipsText.text = $"{player.Wallet.Chips} chips    {player.Deck.CardIds.Count} cards";

            var interactor = player.GetComponent<PlayerInteractor>();
            string prompt = interactor != null ? interactor.CurrentPrompt : null;
            string key = player.InputReader != null ? player.InputReader.InteractKeyName : "E";
            _promptText.text = string.IsNullOrEmpty(prompt) ? "" : $"[{key}] {prompt}";

            int readings = progression.PendingOffers;
            bool showTarot = readings > 0 && !TarotCardPickerUI.IsOpen;
            string tarotKey = player.InputReader != null ? player.InputReader.TarotKeyName : "Tab";
            _tarotText.text = showTarot ? $"[{tarotKey}] {readings} tarot reading{(readings == 1 ? "" : "s")} ready" : "";
            if (showTarot)
            {
                Color c = UIFactory.Gold;
                c.a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                _tarotText.color = c;
            }

            _downedText.text = player.IsDowned ? "DOWN - you'll be revived on the next floor" : "";

            for (int i = 0; i < 2; i++)
            {
                var slot = (AbilitySlot)i;
                AbilityDefinition def = player.Abilities.Get(slot);
                float remaining = player.Abilities.CooldownRemaining(slot);
                float duration = Mathf.Max(0.01f, player.Abilities.LastCooldownDuration(slot));
                _abilityFill[i].anchorMax = new Vector2(1f, remaining > 0f ? Mathf.Clamp01(remaining / duration) : 0f);
                string keyName = i == 0 ? "LMB" : "RMB";
                string cd = remaining > 0.05f && duration > 0.5f ? $"\n{remaining:0.0}s" : "";
                _abilityText[i].text = def != null ? $"{keyName}\n{def.DisplayName}{cd}" : keyName;
            }
        }

        private void UpdateFloorInfo()
        {
            RunManager run = RunManager.Instance;
            FloorManager floor = FloorManager.Instance;
            if (run == null || floor == null)
            {
                _floorText.text = _roomText.text = "";
                return;
            }

            int minutes = Mathf.FloorToInt(run.RunSeconds / 60f);
            int seconds = Mathf.FloorToInt(run.RunSeconds % 60f);
            string floorName = floor.Definition != null ? floor.Definition.DisplayName : "";
            _floorText.text = $"Floor {run.FloorNumber + 1}: {floorName}    {minutes:00}:{seconds:00}    Difficulty {run.Difficulty:0.0}";

            string boss = floor.IsComplete
                ? "Boss defeated - find the exit"
                : $"Rooms cleared {Mathf.Min(floor.ClearedCombatRooms, floor.CombatRoomsNeededForBoss)}/{floor.CombatRoomsNeededForBoss} to face the boss";
            PlayerCharacter player = PlayerCharacter.Local;
            RoomController room = player != null ? RoomController.FindContaining(player.transform.position) : null;
            string here = room != null ? $"{room.Label}: {room.Objective}\n" : "";
            _roomText.text = here + boss;
        }

        private void UpdateBoss()
        {
            BossController boss = BossController.Active;
            bool show = boss != null && boss.Health != null && boss.Health.IsAlive;
            _bossRoot.SetActive(show);
            if (!show) return;
            UIFactory.SetFill(_bossFill, boss.Health.Fraction);
            var shield = boss.GetComponent<ShieldUntilTargetsDestroyed>();
            string shielded = shield != null && shield.ShieldUp ? "  [SHIELDED]" : "";
            _bossText.text = $"{boss.Title}  -  {boss.PhaseName}{shielded}";
        }

        private void UpdateToasts()
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                Toast toast = _toasts[i];
                if (toast.Label == null)
                {
                    _toasts.RemoveAt(i);
                    continue;
                }
                float left = toast.Until - Time.time;
                if (left <= 0f)
                {
                    Destroy(toast.Label.transform.parent.gameObject);
                    _toasts.RemoveAt(i);
                    continue;
                }
                Color c = toast.Label.color;
                c.a = Mathf.Clamp01(left / 0.5f);
                toast.Label.color = c;
            }
        }
    }
}
