using System.Collections.Generic;
using GamblersParadise.Cards;
using GamblersParadise.Player;
using UnityEngine;
using UnityEngine.UI;

namespace GamblersParadise.UI
{
    /// <summary>
    /// Shows the local player's tarot card offers: pick 1 of 3 by clicking or pressing 1-3. The game
    /// keeps running (co-op), but movement and shooting are blocked while it is open.
    /// </summary>
    public class TarotCardPickerUI : MonoBehaviour
    {
        private struct PendingOffer
        {
            public int Id;
            public TarotCardDefinition[] Cards;
            public string Source;
        }

        [SerializeField] private AudioClip pickSound;

        private readonly Queue<PendingOffer> _queue = new Queue<PendingOffer>();
        private GameObject _root;
        private Text _title;
        private readonly List<GameObject> _cards = new List<GameObject>();
        private PlayerCharacter _player;
        private PendingOffer _current;
        private bool _open;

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
            UIFactory.Label(hint, "Click a card or press 1 / 2 / 3", 24, TextAnchor.MiddleCenter, Color.white);

            _root.SetActive(false);
            PlayerCharacter.LocalSpawned += Bind;
            if (PlayerCharacter.Local != null) Bind(PlayerCharacter.Local);
        }

        private void OnDestroy()
        {
            PlayerCharacter.LocalSpawned -= Bind;
            if (_player != null) _player.Progression.OfferReceived -= OnOffer;
        }

        private void Bind(PlayerCharacter player)
        {
            if (_player != null) _player.Progression.OfferReceived -= OnOffer;
            _player = player;
            _queue.Clear();
            if (_open) Close();
            _player.Progression.OfferReceived += OnOffer;
        }

        private void OnOffer(int offerId, TarotCardDefinition[] cards, string source)
        {
            _queue.Enqueue(new PendingOffer { Id = offerId, Cards = cards, Source = source });
            if (!_open) ShowNext();
        }

        private void Update()
        {
            if (!_open) return;
            if (_player == null)
            {
                Close();
                return;
            }
            int key = PlayerInputReader.CardChoicePressed();
            if (key >= 0 && key < _current.Cards.Length) Choose(key);
        }

        private void ShowNext()
        {
            if (_queue.Count == 0 || _player == null) return;
            _current = _queue.Dequeue();
            _title.text = $"{_current.Source}: choose your fate";

            foreach (GameObject card in _cards) Destroy(card);
            _cards.Clear();
            int count = _current.Cards.Length;
            for (int i = 0; i < count; i++)
                _cards.Add(BuildCard(_current.Cards[i], i, count));

            _root.SetActive(true);
            if (!_open)
            {
                _open = true;
                _player.InputReader?.PushBlock();
                SetMouseLook(false);
            }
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

        private void Choose(int index)
        {
            if (!_open || _player == null) return;
            _player.Progression.Choose(_current.Id, index);
            if (pickSound != null) AudioSource.PlayClipAtPoint(pickSound, _player.transform.position, 0.7f);
            if (_queue.Count > 0) ShowNext();
            else Close();
        }

        private void Close()
        {
            _root.SetActive(false);
            if (!_open) return;
            _open = false;
            if (_player != null)
            {
                _player.InputReader?.PopBlock();
                SetMouseLook(true);
            }
        }

        private void SetMouseLook(bool enabled)
        {
            if (_player != null && _player.Controller != null) _player.Controller.cameraCanMove = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }
    }
}
