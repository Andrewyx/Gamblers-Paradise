using System.Collections.Generic;
using GamblersParadise.Cards;
using GamblersParadise.Player;
using UnityEngine;
using UnityEngine.UI;

namespace GamblersParadise.UI
{
    /// <summary>
    /// The tarot reading menu. Offers (level-ups, safes, slot machines) pile up without interrupting
    /// play; the player opens the menu with the tarot key (Tab) when it's safe and picks 1 of 3 for
    /// each pending reading in turn, by clicking or pressing 1-3. Tab or Esc closes it and keeps the
    /// rest for later. The game keeps running (co-op), but movement and shooting are blocked while open.
    /// </summary>
    public class TarotCardPickerUI : MonoBehaviour
    {
        private struct PendingOffer
        {
            public int Id;
            public TarotCardDefinition[] Cards;
            public string Source;
        }

        /// <summary>How long to wait for the server's next offer after a pick before giving up.</summary>
        private const float NextOfferTimeout = 2f;

        [SerializeField] private AudioClip pickSound;

        private GameObject _root;
        private Text _title;
        private Text _hint;
        private readonly List<GameObject> _cards = new List<GameObject>();
        private PlayerCharacter _player;

        // The server sends one offer at a time (the front of its queue); this is the latest one.
        private PendingOffer _offer;
        private bool _hasOffer;
        private bool _open;
        private bool _waitingForNext;
        private float _waitTimer;

        /// <summary>True while the local player has the menu open.</summary>
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        private void Awake()
        {
            UIFactory.EnsureEventSystem();
            Canvas canvas = UIFactory.CreateCanvas("Card Picker Canvas", 20, transform);
            RectTransform dim = UIFactory.Stretch("Dim", canvas.transform);
            UIFactory.Panel(dim, new Color(0f, 0f, 0f, 0.6f));
            _root = dim.gameObject;

            RectTransform title = UIFactory.Rect("Title", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1200f, 70f));
            _title = UIFactory.Label(title, "", 40, TextAnchor.MiddleCenter, UIFactory.Gold);

            RectTransform hint = UIFactory.Rect("Hint", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1200f, 50f));
            _hint = UIFactory.Label(hint, "", 24, TextAnchor.MiddleCenter, Color.white);

            _root.SetActive(false);
            PlayerCharacter.LocalSpawned += Bind;
            if (PlayerCharacter.Local != null) Bind(PlayerCharacter.Local);
        }

        private void OnDestroy()
        {
            PlayerCharacter.LocalSpawned -= Bind;
            if (_player != null) _player.Progression.OfferReceived -= OnOffer;
            if (_open) IsOpen = false;
        }

        private void Bind(PlayerCharacter player)
        {
            if (_player != null) _player.Progression.OfferReceived -= OnOffer;
            if (_open) Close();
            _player = player;
            _hasOffer = false;
            _waitingForNext = false;
            _player.Progression.OfferReceived += OnOffer;
        }

        private void OnOffer(int offerId, TarotCardDefinition[] cards, string source)
        {
            _offer = new PendingOffer { Id = offerId, Cards = cards, Source = source };
            _hasOffer = true;
            if (_open) ShowOffer();
            else Toasts.Show($"Tarot reading ready ({source}) - press [{KeyName}]");
        }

        private string KeyName => _player != null && _player.InputReader != null ? _player.InputReader.TarotKeyName : "Tab";

        private void Update()
        {
            if (_player == null)
            {
                if (_open) Close();
                return;
            }
            PlayerInputReader input = _player.InputReader;
            bool togglePressed = input != null && input.TarotMenuPressed;

            if (!_open)
            {
                if (!togglePressed) return;
                if (_hasOffer) Open();
                else Toasts.Show("No tarot readings waiting.", 1.5f);
                return;
            }

            if (togglePressed || PlayerInputReader.CancelPressed)
            {
                Close();
                return;
            }

            if (_waitingForNext)
            {
                _waitTimer += Time.unscaledDeltaTime;
                if (_hasOffer) ShowOffer();
                else if (_player.Progression.PendingOffers == 0 || _waitTimer > NextOfferTimeout) Close();
                return;
            }

            int key = PlayerInputReader.CardChoicePressed();
            if (_hasOffer && key >= 0 && key < _offer.Cards.Length) Choose(key);
        }

        private void Open()
        {
            _open = true;
            IsOpen = true;
            _root.SetActive(true);
            _player.InputReader?.PushBlock();
            SetMouseLook(false);
            ShowOffer();
        }

        private void Close()
        {
            _root.SetActive(false);
            ClearCards();
            _waitingForNext = false;
            if (!_open) return;
            _open = false;
            IsOpen = false;
            if (_player != null)
            {
                _player.InputReader?.PopBlock();
                SetMouseLook(true);
            }
        }

        private void ShowOffer()
        {
            _waitingForNext = false;
            ClearCards();
            int pending = Mathf.Max(1, _player.Progression.PendingOffers);
            string more = pending > 1 ? $"   ({pending} readings waiting)" : "";
            _title.text = $"{_offer.Source}: choose your fate{more}";
            _hint.text = $"Click a card or press 1 / 2 / 3        [{KeyName}] / [Esc] save for later";
            int count = _offer.Cards.Length;
            for (int i = 0; i < count; i++) _cards.Add(BuildCard(_offer.Cards[i], i, count));
        }

        private void Choose(int index)
        {
            if (!_open || !_hasOffer || _player == null) return;
            _player.Progression.Choose(_offer.Id, index);
            if (pickSound != null) AudioSource.PlayClipAtPoint(pickSound, _player.transform.position, 0.7f);

            // Wait for the server's next offer (if any) and keep the menu open for it.
            _hasOffer = false;
            _waitingForNext = true;
            _waitTimer = 0f;
            ClearCards();
            _title.text = "Shuffling the deck...";
        }

        private void ClearCards()
        {
            foreach (GameObject card in _cards) Destroy(card);
            _cards.Clear();
        }

        private GameObject BuildCard(TarotCardDefinition card, int index, int count)
        {
            const float width = 340f, height = 500f, gap = 40f;
            float x = (index - (count - 1) / 2f) * (width + gap);
            Color rarity = card != null ? TarotCardDefinition.RarityColor(card.rarity) : Color.gray;

            RectTransform frame = UIFactory.Rect($"Card{index}", _root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(width, height));
            Image border = UIFactory.Panel(frame, rarity);
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = border;
            int choice = index;
            button.onClick.AddListener(() => Choose(choice));

            RectTransform face = UIFactory.Stretch("Face", frame, 6f);
            UIFactory.Panel(face, new Color(0.08f, 0.05f, 0.12f, 0.97f));

            if (card == null)
            {
                UIFactory.Label(face, "???", 30, TextAnchor.MiddleCenter, Color.white);
                return frame.gameObject;
            }

            RectTransform numeral = UIFactory.Rect("Numeral", face, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(width - 30f, 50f));
            UIFactory.Label(numeral, card.numeral, 36, TextAnchor.MiddleCenter, UIFactory.Gold);

            RectTransform name = UIFactory.Rect("Name", face, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(width - 30f, 80f));
            UIFactory.Label(name, card.DisplayName, 30, TextAnchor.MiddleCenter, Color.white);

            RectTransform rarityLabel = UIFactory.Rect("Rarity", face, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(width - 30f, 30f));
            UIFactory.Label(rarityLabel, card.rarity.ToString().ToUpperInvariant(), 20, TextAnchor.MiddleCenter, rarity);

            if (card.Icon != null)
            {
                RectTransform icon = UIFactory.Rect("Icon", face, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(110f, 110f));
                var image = icon.gameObject.AddComponent<Image>();
                image.sprite = card.Icon;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            RectTransform desc = UIFactory.Rect("Description", face, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(width - 40f, 170f));
            UIFactory.Label(desc, card.Description, 22, TextAnchor.UpperCenter, Color.white);

            RectTransform keyHint = UIFactory.Rect("Key", face, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(width - 30f, 36f));
            UIFactory.Label(keyHint, $"[{index + 1}]", 24, TextAnchor.MiddleCenter, UIFactory.Gold);
            return frame.gameObject;
        }

        private void SetMouseLook(bool enabled)
        {
            if (_player != null && _player.Controller != null) _player.Controller.cameraCanMove = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }
    }
}
