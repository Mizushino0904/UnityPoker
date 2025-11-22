using System.Collections.Generic;
using UnityEngine;

namespace TexasHoldem
{
    /// <summary>
    /// トランプデッキクラス（改善版）
    /// 52枚のカードを管理し、シャッフルとドロー機能を提供
    /// </summary>
    public class Deck : MonoBehaviour
    {
        public List<Card> cards = new List<Card>();
        
        /// <summary>
        /// デッキを初期化（52枚のカードを作成）
        /// </summary>
        public void Initialize()
        {
            cards.Clear();
            
            foreach (Suit suit in System.Enum.GetValues(typeof(Suit)))
            {
                foreach (Rank rank in System.Enum.GetValues(typeof(Rank)))
                {
                    cards.Add(new Card(suit, rank));
                }
            }
            
            Debug.Log($"Deck initialized with {cards.Count} cards");
        }
        
        /// <summary>
        /// PokerGameManagerとの互換性のため、Initializeのエイリアスを提供
        /// </summary>
        public void InitializeDeck()
        {
            Initialize();
        }
        
        /// <summary>
        /// デッキをシャッフル（Fisher-Yatesアルゴリズム）
        /// </summary>
        public void Shuffle()
        {
            if (cards.Count == 0)
            {
                Debug.LogWarning("Cannot shuffle an empty deck. Call Initialize() first.");
                return;
            }
            
            for (int i = 0; i < cards.Count; i++)
            {
                Card temp = cards[i];
                int randomIndex = Random.Range(i, cards.Count);
                cards[i] = cards[randomIndex];
                cards[randomIndex] = temp;
            }
            
            Debug.Log("Deck shuffled");
        }
        
        /// <summary>
        /// デッキの一番上からカードを1枚引く
        /// </summary>
        /// <returns>引いたカード（デッキが空の場合はnull）</returns>
        public Card DrawCard()
        {
            if (cards.Count == 0)
            {
                Debug.LogError("Cannot draw card: Deck is empty!");
                return null;
            }
            
            Card card = cards[0];
            cards.RemoveAt(0);
            return card;
        }
        
        /// <summary>
        /// デッキに残っているカードの枚数を取得
        /// </summary>
        public int GetRemainingCards()
        {
            return cards.Count;
        }
        
        /// <summary>
        /// デッキが空かどうか確認
        /// </summary>
        public bool IsEmpty()
        {
            return cards.Count == 0;
        }
        
        /// <summary>
        /// デッキをリセット（再初期化）
        /// </summary>
        public void Reset()
        {
            Initialize();
            Shuffle();
        }
    }
}