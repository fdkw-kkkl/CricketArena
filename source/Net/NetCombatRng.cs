using System;

namespace CricketArena
{
    /// <summary>
    /// 4.29.47：联机整场战斗结算共用的确定性随机流。
    /// 每个回合都由房主发来的 seed 重新起步，双方按相同顺序调用即可得到相同的
    /// 行动失败、伤害骰、命中/招架/闪避、愤怒/懦弱等全部随机结果。
    /// 不使用 UnityEngine.Random，也不读写游戏全局随机状态。
    /// </summary>
    internal sealed class CombatRngCore
    {
        private ulong _state;
        public int Calls { get; private set; }

        /// <summary>
        /// 4.29.48：由开战时房主下发的整场种子和回合号派生本回合种子。
        /// 这样在 StartRound 开始前双方就已知道当前回合的种子，不必等到出招交换。
        /// 纯整数运算，结果与平台/运行时随机状态无关。
        /// </summary>
        public static int DeriveRoundSeed(int matchSeed, int round)
        {
            unchecked
            {
                ulong x = ((ulong)(uint)matchSeed << 32) | (uint)round;
                x ^= 0xA0761D6478BD642FUL;   // 与回合内流使用不同域，避免同种子同起点
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                x ^= x >> 31;
                int seed = (int)(x ^ (x >> 32));
                return seed != 0 ? seed : 0x6D2B79F5;
            }
        }

        public void Seed(int seed, int round)
        {
            // SplitMix64：种子只取低 32 位，混入回合号后展开成非零 64 位状态。
            unchecked
            {
                ulong x = ((ulong)(uint)seed << 32) | (uint)round;
                x ^= 0xD1B54A32D192ED03UL;
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                _state = x ^ (x >> 31);
                if (_state == 0UL) _state = 0x9E3779B97F4A7C15UL;
            }
            Calls = 0;
        }

        private ulong NextU64()
        {
            unchecked
            {
                Calls++;
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>等价于 UnityEngine.Random.value：[0,1) 的 24 位均匀浮点数。</summary>
        public float NextValue()
        {
            return (NextU64() >> 40) * (1f / 16777216f);
        }

        /// <summary>等价于 UnityEngine.Random.Range(float,float)。</summary>
        public float NextRange(float minInclusive, float maxInclusive)
        {
            if (maxInclusive <= minInclusive) return minInclusive;
            return minInclusive + (maxInclusive - minInclusive) * NextValue();
        }

        /// <summary>等价于 UnityEngine.Random.Range(int,int) 的 [min,maxExclusive)。</summary>
        public int NextRange(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)((long)maxExclusive - (long)minInclusive);
            ulong r = NextU64();
            // 拒绝采样，避免取模偏差。
            ulong limit = ulong.MaxValue - (ulong.MaxValue % span);
            while (r >= limit)
            {
                r = NextU64();
                limit = ulong.MaxValue - (ulong.MaxValue % span);
            }
            return (int)((long)minInclusive + (long)(r % span));
        }

        /// <summary>掷一颗 1..sides 的骰子；sides&lt;1 沿用原版 Range(1,sides+1) 的退化行为。</summary>
        public int NextDie(int sides)
        {
            if (sides <= 0) return 1;
            return NextRange(1, sides + 1);
        }
    }
}
