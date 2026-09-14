using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace AlgoDemos.String
{
    /// <summary>
    /// creates unique IDs for strings of length 20 characters (alphanumeric)
    /// </summary>
    public class String2UniqueID
    {
        private const string Alphabet = "abcdefghijklmnopqrstuvwxyz"; // customize as needed
        private const int MaxLength = 20;

        private static readonly BigInteger Base = Alphabet.Length + 1; // +1 = padding marker
        private static readonly int BitLength =
            (int)Math.Ceiling(BigInteger.Log(BigInteger.Pow(Base, MaxLength), 2));

        public static BitArray Encode(string input)
        {
            if (input.Length > MaxLength)
                throw new ArgumentException($"Max length is {MaxLength}");

            BigInteger value = 0;
            foreach (char c in input)
            {
                int digit = Alphabet.IndexOf(c);
                if (digit < 0) throw new ArgumentException($"'{c}' not in alphabet");
                value = value * Base + digit;
            }
            for (int i = input.Length; i < MaxLength; i++)
                value = value * Base + Alphabet.Length; // pad with the reserved symbol

            byte[] bytes = value.ToByteArray(isUnsigned: true, isBigEndian: false);
            var bits = new BitArray(bytes) { Length = BitLength };
            return bits;
        }

        public static string Decode(BitArray bits)
        {
            int byteLen = (bits.Length + 7) / 8;
            byte[] bytes = new byte[byteLen];
            bits.CopyTo(bytes, 0);
            BigInteger value = new BigInteger(bytes, isUnsigned: true, isBigEndian: false);

            var chars = new List<char>();
            for (int i = 0; i < MaxLength; i++)
            {
                BigInteger divisor = BigInteger.Pow(Base, MaxLength - 1 - i);
                int digit = (int)(value / divisor);
                value -= digit * divisor;
                if (digit == Alphabet.Length) break; // hit padding -> string ended here
                chars.Add(Alphabet[digit]);
            }
            return new string(chars.ToArray());
        }
    }
}
