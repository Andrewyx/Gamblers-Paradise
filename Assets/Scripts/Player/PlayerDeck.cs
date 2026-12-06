using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using GamblersParadise.Cards;
using GamblersParadise.Content;
using GamblersParadise.Events;
using UnityEngine;

namespace GamblersParadise.Player
{
    /// <summary>
    /// The tarot cards a player holds. The server applies each card's effects; clients see the
    /// list of card ids.
    /// </summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public class PlayerDeck : NetworkBehaviour
    {
        /// <summary>One owned copy of a card. Used as the modifier source so it can be removed alone.</summary>
        private sealed class OwnedCard
        {
            public TarotCardDefinition Definition;
            public int Stack;
        }

        private readonly SyncList<string> _cardIds = new SyncList<string>();
        private readonly List<OwnedCard> _owned = new List<OwnedCard>();
        private PlayerCharacter _player;

        /// <summary>Server and clients: the card list changed.</summary>
        public event Action Changed;

        public IReadOnlyList<string> CardIds => _cardIds;

        private void Awake()
        {
            _player = GetComponent<PlayerCharacter>();
            _cardIds.OnChange += (_, _, _, _, _) => Changed?.Invoke();
        }

        public int CountOf(TarotCardDefinition card)
        {
            int count = 0;
            foreach (string id in _cardIds)
                if (id == card.Id) count++;
            return count;
        }

        /// <summary>True if the card may still be offered (character allowed, below max stacks).</summary>
        public bool CanTake(TarotCardDefinition card)
        {
            if (card == null || !card.IsAllowedFor(_player.Character)) return false;
            return card.maxStacks <= 0 || CountOf(card) < card.maxStacks;
        }

        /// <summary>Server: add a card and apply its effects.</summary>
        public void AddCard(TarotCardDefinition card)
        {
            if (!IsServerInitialized || card == null) return;
            var owned = new OwnedCard { Definition = card, Stack = CountOf(card) + 1 };
            _owned.Add(owned);
            _cardIds.Add(card.Id);
            Apply(owned);
            GameEvents.RaiseCardTaken(_player, card);
        }

        /// <summary>Server: remove every card and undo its effects.</summary>
        public void ClearAll()
        {
            if (!IsServerInitialized) return;
            foreach (OwnedCard owned in _owned)
                foreach (CardEffect effect in owned.Definition.effects)
                    effect?.Remove(ContextFor(owned));
            _owned.Clear();
            _cardIds.Clear();
        }

        /// <summary>Server: re-apply every held card (after stats were re-initialized).</summary>
        public void ReapplyAll()
        {
            if (!IsServerInitialized) return;
            foreach (OwnedCard owned in _owned) Apply(owned);
        }

        private void Apply(OwnedCard owned)
        {
            foreach (CardEffect effect in owned.Definition.effects)
            {
                if (effect == null) continue;
                try { effect.Apply(ContextFor(owned)); }
                catch (Exception e) { Debug.LogException(e, this); }
            }
        }

        private CardContext ContextFor(OwnedCard owned) => new CardContext
        {
            Player = _player,
            Stats = _player.Stats,
            Abilities = _player.Abilities,
            Source = owned,
            Stack = owned.Stack,
        };

        public static TarotCardDefinition Resolve(string id) => ContentDatabase.Get<TarotCardDefinition>(id);
    }
}
