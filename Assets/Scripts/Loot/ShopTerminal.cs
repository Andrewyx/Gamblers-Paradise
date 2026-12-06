using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Cards;
using GamblersParadise.Player;
using GamblersParadise.UI;
using UnityEngine;

namespace GamblersParadise.Loot
{
    /// <summary>Sells one specific tarot card for chips. The card is visible before buying.</summary>
    public class ShopTerminal : NetworkBehaviour, IInteractable
    {
        [Tooltip("The floating card model; hidden once sold.")]
        [SerializeField] private Transform cardDisplay;
        [SerializeField] private float displaySpinSpeed = 60f;
        [SerializeField] private AudioClip buySound;

        private readonly SyncVar<string> _cardId = new SyncVar<string>();
        private readonly SyncVar<int> _price = new SyncVar<int>();
        private readonly SyncVar<bool> _sold = new SyncVar<bool>();

        public TarotCardDefinition Card => PlayerDeck.Resolve(_cardId.Value);

        private void Awake() => _sold.OnChange += (_, sold, _) => { if (cardDisplay != null) cardDisplay.gameObject.SetActive(!sold); };

        /// <summary>Server: put a card on sale.</summary>
        public void Stock(TarotCardDefinition card, int price)
        {
            _cardId.Value = card != null ? card.Id : string.Empty;
            _price.Value = Mathf.Max(0, price);
            _sold.Value = card == null;
        }

        public string GetPrompt(PlayerCharacter player)
        {
            if (_sold.Value) return "Sold out";
            TarotCardDefinition card = Card;
            if (card == null) return null;
            string afford = player != null && player.Wallet.Chips < _price.Value ? "  - not enough chips" : "";
            return $"Buy {card.numeral} {card.DisplayName} [{card.rarity}] ({_price.Value} chips){afford}\n{card.Description}";
        }

        public bool CanInteract(PlayerCharacter player)
        {
            TarotCardDefinition card = Card;
            return !_sold.Value && card != null && player != null && player.Wallet.Chips >= _price.Value && player.Deck.CanTake(card);
        }

        public void Interact(PlayerCharacter player)
        {
            if (!IsServerInitialized || !CanInteract(player) || !player.Wallet.TrySpend(_price.Value)) return;
            TarotCardDefinition card = Card;
            player.Deck.AddCard(card);
            _sold.Value = true;
            BoughtRpc(player.OwnerId, card.DisplayName);
        }

        [ObserversRpc]
        private void BoughtRpc(int playerClientId, string cardName)
        {
            if (buySound != null) AudioSource.PlayClipAtPoint(buySound, transform.position, 0.8f);
            if (PlayerCharacter.Local != null && PlayerCharacter.Local.OwnerId == playerClientId)
                Toasts.Show($"Bought {cardName}");
        }

        private void Update()
        {
            if (cardDisplay != null && cardDisplay.gameObject.activeSelf)
                cardDisplay.Rotate(0f, displaySpinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
