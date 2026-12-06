using System;
using Unity.Netcode;

namespace CatFishSlap.Phase4
{
    public enum SlapDirection { Left = 0, Right = 1 }

    // Attacker moves use 0..2 as Whack, Sweep, Poke; defender moves as Guard, Dodge, Counter.
    public enum SlapMove { Whack = 0, Sweep = 1, Poke = 2 }
    public enum DefenseMove { Guard = 0, Dodge = 1, Counter = 2 }
    public enum SlapStepOutcome { Blocked, Hit, Glance }

    [Serializable]
    public struct SlapResult : INetworkSerializable, IEquatable<SlapResult>
    {
        public int SlapId;
        public int Attack0, Attack1, Attack2;
        public int Defense0, Defense1, Defense2;
        public int HitMask;
        public int Damage;
        public int DefenderHp;
        public bool Resolved;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref SlapId);
            serializer.SerializeValue(ref Attack0);
            serializer.SerializeValue(ref Attack1);
            serializer.SerializeValue(ref Attack2);
            serializer.SerializeValue(ref Defense0);
            serializer.SerializeValue(ref Defense1);
            serializer.SerializeValue(ref Defense2);
            serializer.SerializeValue(ref HitMask);
            serializer.SerializeValue(ref Damage);
            serializer.SerializeValue(ref DefenderHp);
            serializer.SerializeValue(ref Resolved);
        }

        public bool Equals(SlapResult other) => SlapId == other.SlapId && Attack0 == other.Attack0 &&
            Attack1 == other.Attack1 && Attack2 == other.Attack2 && Defense0 == other.Defense0 &&
            Defense1 == other.Defense1 && Defense2 == other.Defense2 && HitMask == other.HitMask &&
            Damage == other.Damage && DefenderHp == other.DefenderHp && Resolved == other.Resolved;
    }

    [Serializable]
    public struct MatchPublicState : INetworkSerializable, IEquatable<MatchPublicState>
    {
        public int Round;
        public int Player1Wins;
        public int Player2Wins;
        public int MatchWinner;
        public int RoundWinner;
        public int SlapId;
        public int Attacker;
        public int Player1Seconds;
        public int Player2Seconds;
        public int RevealedSteps;
        public bool Player1Locked;
        public bool Player2Locked;
        public SlapResult Slap;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Player1Wins);
            serializer.SerializeValue(ref Player2Wins);
            serializer.SerializeValue(ref MatchWinner);
            serializer.SerializeValue(ref RoundWinner);
            serializer.SerializeValue(ref SlapId);
            serializer.SerializeValue(ref Attacker);
            serializer.SerializeValue(ref Player1Seconds);
            serializer.SerializeValue(ref Player2Seconds);
            serializer.SerializeValue(ref RevealedSteps);
            serializer.SerializeValue(ref Player1Locked);
            serializer.SerializeValue(ref Player2Locked);
            serializer.SerializeValue(ref Slap);
        }

        public bool Equals(MatchPublicState other) => Round == other.Round &&
            Player1Wins == other.Player1Wins && Player2Wins == other.Player2Wins &&
            MatchWinner == other.MatchWinner && RoundWinner == other.RoundWinner &&
            SlapId == other.SlapId && Attacker == other.Attacker &&
            Player1Seconds == other.Player1Seconds && Player2Seconds == other.Player2Seconds &&
            RevealedSteps == other.RevealedSteps && Player1Locked == other.Player1Locked &&
            Player2Locked == other.Player2Locked && Slap.Equals(other.Slap);
    }

    // Server-only pattern state. No directions enter a NetworkVariable before both players lock.
    public sealed class SlapRound
    {
        private readonly int[][] patterns = { null, null };
        private readonly double[] deadlines = new double[2];
        private bool resolved;

        public int Id { get; }
        public int Attacker { get; }
        public bool BothLocked => patterns[0] != null && patterns[1] != null;
        public bool Resolved => resolved;
        public bool Locked(int player) => patterns[Index(player)] != null;
        public int SecondsLeft(int player, double now) => Math.Max(0, (int)Math.Ceiling(deadlines[Index(player)] - now));

        public SlapRound(int id, int attacker, double startedAt, int seconds1, int seconds2)
        {
            if (id < 1 || (attacker != 1 && attacker != 2) || seconds1 < 0 || seconds2 < 0)
                throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
            Attacker = attacker;
            deadlines[0] = startedAt + seconds1;
            deadlines[1] = startedAt + seconds2;
        }

        public bool TryLock(int player, int id, int[] pattern, double now)
        {
            if ((player != 1 && player != 2) || id != Id || resolved || !Valid(pattern)) return false;
            var index = player - 1;
            if (patterns[index] != null || now > deadlines[index]) return false;
            patterns[index] = (int[])pattern.Clone();
            return true;
        }

        public bool Expire(int player, double now, Random random)
        {
            var index = Index(player);
            if (resolved || patterns[index] != null || now < deadlines[index]) return false;
            patterns[index] = new[] { random.Next(MoveCount), random.Next(MoveCount), random.Next(MoveCount) };
            return true;
        }

        public SlapResult Resolve(int defenderHp, int damagePerHit)
        {
            if (!BothLocked || resolved) throw new InvalidOperationException("Slap is not ready to resolve.");
            resolved = true;
            return Compare(Id, patterns[Attacker - 1], patterns[2 - Attacker], defenderHp, damagePerHit);
        }

        public const int MoveCount = 3;
        // Damage dealt by a Glance (the attacker's move is neither stopped nor does it beat the defense).
        public const int GlanceDamage = 0;

        public static bool Valid(int[] pattern) => pattern != null && pattern.Length == 3 &&
            Array.TrueForAll(pattern, move => move >= 0 && move < MoveCount);

        // Move triplet: attack Whack/Sweep/Poke (0/1/2) against defense Guard/Dodge/Counter (0/1/2).
        // The defense with the same index stops the attack; the next index is beaten by it; the third glances.
        public static SlapStepOutcome Outcome(int attack, int defense)
        {
            if (attack < 0 || attack >= MoveCount || defense < 0 || defense >= MoveCount)
                throw new ArgumentOutOfRangeException(nameof(attack));
            if (attack == defense) return SlapStepOutcome.Blocked;
            return defense == (attack + 1) % MoveCount ? SlapStepOutcome.Hit : SlapStepOutcome.Glance;
        }

        public static SlapResult Compare(int id, int[] attack, int[] defense, int defenderHp, int damagePerHit = 1)
        {
            if (!Valid(attack) || !Valid(defense) || defenderHp < 0 || damagePerHit < 1)
                throw new ArgumentException("Invalid Slap comparison.");
            var mask = 0;
            var damage = 0;
            for (var i = 0; i < 3; i++)
            {
                var outcome = Outcome(attack[i], defense[i]);
                if (outcome == SlapStepOutcome.Hit) { mask |= 1 << i; damage += damagePerHit; }
                else if (outcome == SlapStepOutcome.Glance && GlanceDamage > 0) damage += GlanceDamage;
            }
            return new SlapResult
            {
                SlapId = id, Attack0 = attack[0], Attack1 = attack[1], Attack2 = attack[2],
                Defense0 = defense[0], Defense1 = defense[1], Defense2 = defense[2],
                HitMask = mask, Damage = damage, DefenderHp = Math.Max(0, defenderHp - damage), Resolved = true
            };
        }

        private static int Index(int player)
        {
            if (player != 1 && player != 2) throw new ArgumentOutOfRangeException(nameof(player));
            return player - 1;
        }
    }

}
