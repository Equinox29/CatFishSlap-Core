namespace CatFishSlap.Phase4
{
    public sealed class BestOfThree
    {
        public int Round { get; private set; } = 1;
        public int Player1Wins { get; private set; }
        public int Player2Wins { get; private set; }
        public int RoundWinner { get; private set; }
        public int MatchWinner { get; private set; }

        public bool Award(int winner)
        {
            if ((winner != 1 && winner != 2) || RoundWinner != 0 || MatchWinner != 0) return false;
            RoundWinner = winner;
            if (winner == 1) Player1Wins++; else Player2Wins++;
            if ((winner == 1 ? Player1Wins : Player2Wins) == 2) MatchWinner = winner;
            return true;
        }

        public bool NextRound()
        {
            if (RoundWinner == 0 || MatchWinner != 0 || Round >= 3) return false;
            Round++;
            RoundWinner = 0;
            return true;
        }
    }
}
