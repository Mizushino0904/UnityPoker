using UnityEngine;

namespace TexasHoldem
{
    public enum Suit { Hearts, Diamonds, Clubs, Spades }
    public enum Rank { Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King, Ace }

    [System.Serializable]
    public class Card
    {
        public Suit suit;
        public Rank rank;
        public Sprite cardSprite;
        public GameObject cardObject;
        
        public Card(Suit s, Rank r)
        {
            suit = s;
            rank = r;
        }

        public int GetValue()
        {
            return (int)rank;
        }

        public string GetCardName()
        {
            return $"{rank} of {suit}";
        }
    }
}