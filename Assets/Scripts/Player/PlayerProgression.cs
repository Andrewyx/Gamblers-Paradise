using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Cards;
using GamblersParadise.Core;
using GamblersParadise.Events;
using GamblersParadise.Game;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>
    /// XP, levels and tarot card offers. The server draws offers (level-ups, chests, slot machines)
    /// and queues them; the owner's UI shows one at a time and sends back the choice.
    /// </summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public class PlayerProgression : NetworkBehaviour
    {
        private sealed class Offer
        {
            public int Id;
            public List<TarotCardDefinition> Cards;
            public string Source;
        }

        [SerializeField] private int cardsPerOffer = 3;
        [SerializeField] private float xpForFirstLevel = 20f;
        [Tooltip("Each level needs this many times more XP than the last.")]
        [SerializeField] private float xpGrowth = 1.3f;

        private readonly SyncVar<int> _level = new SyncVar<int>(1);
        private readonly SyncVar<float> _xp = new SyncVar<float>();
        private readonly SyncVar<int> _pendingOffers = new SyncVar<int>();

        private readonly Queue<Offer> _offers = new Queue<Offer>();
        private readonly System.Random _rng = GamblersParadise.Core.SeedSource.Create();
        private int _nextOfferId = 1;
        private PlayerCharacter _player;

        /// <summary>Server and clients: XP or level changed.</summary>
        public event Action Changed;
        /// <summary>Owning client: an offer to show (offer id, cards, reason).</summary>
        public event Action<int, TarotCardDefinition[], string> OfferReceived;

        public int Level => _level.Value;
        public float Xp => _xp.Value;
        public float XpToNextLevel => xpForFirstLevel * Mathf.Pow(xpGrowth, _level.Value - 1);
        public int PendingOffers => _pendingOffers.Value;

        private void Awake()
        {
            _player = GetComponent<PlayerCharacter>();
            _level.OnChange += (_, _, _) => Changed?.Invoke();
            _xp.OnChange += (_, _, _) => Changed?.Invoke();
        }

        /// <summary>Server: grant XP, levelling up (and queueing a card offer) as needed.</summary>
        public void AddXp(float amount)
        {
            if (!IsServerInitialized || amount <= 0f) return;
            float xp = _xp.Value + amount;
            while (xp >= XpToNextLevel)
            {
                xp -= XpToNextLevel;
                _level.Value++;
                GameEvents.RaisePlayerLeveledUp(_player, _level.Value);
                QueueCardOffer($"Level {_level.Value}");
            }
            _xp.Value = xp;
        }

        /// <summary>Server: draw cards and queue an offer. Returns false if nothing could be drawn.</summary>
        public bool QueueCardOffer(string source, CardPool poolOverride = null)
        {
            if (!IsServerInitialized) return false;
            CardPool pool = poolOverride != null ? poolOverride : RunManager.Instance != null ? RunManager.Instance.CurrentCardPool : null;
            if (pool == null)
            {
                Debug.LogWarning("No card pool available for a card offer.", this);
                return false;
            }

            float luck = _player.Stats.Get(StatType.Luck);
            List<TarotCardDefinition> cards = pool.Draw(cardsPerOffer, luck, _player.Deck.CanTake, _rng,
                _player.Character != null ? _player.Character.exclusiveCards : null);
            if (cards.Count == 0) return false;

            _offers.Enqueue(new Offer { Id = _nextOfferId++, Cards = cards, Source = source });
            _pendingOffers.Value = _offers.Count;
            if (_offers.Count == 1) SendFront();
            return true;
        }

        /// <summary>Owner: pick card <paramref name="index"/> of the offer (-1 to skip).</summary>
        public void Choose(int offerId, int index)
        {
            if (IsOwner) ChooseServerRpc(offerId, index);
        }

        [ServerRpc]
        private void ChooseServerRpc(int offerId, int index)
        {
            if (_offers.Count == 0 || _offers.Peek().Id != offerId) return;
            Offer offer = _offers.Dequeue();
            if (index >= 0 && index < offer.Cards.Count) _player.Deck.AddCard(offer.Cards[index]);
            _pendingOffers.Value = _offers.Count;
            if (_offers.Count > 0) SendFront();
        }

        /// <summary>Server: back to level 1 with no XP or pending offers.</summary>
        public void ResetProgress()
        {
            if (!IsServerInitialized) return;
            _offers.Clear();
            _pendingOffers.Value = 0;
            _level.Value = 1;
            _xp.Value = 0f;
        }

        private void SendFront()
        {
            Offer offer = _offers.Peek();
            var ids = new string[offer.Cards.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = offer.Cards[i].Id;
            ShowOfferRpc(Owner, offer.Id, ids, offer.Source);
        }

        [TargetRpc]
        private void ShowOfferRpc(NetworkConnection target, int offerId, string[] cardIds, string source)
        {
            var cards = new TarotCardDefinition[cardIds.Length];
            for (int i = 0; i < cardIds.Length; i++) cards[i] = PlayerDeck.Resolve(cardIds[i]);
            OfferReceived?.Invoke(offerId, cards, source);
        }
    }
}
