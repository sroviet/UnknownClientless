using System;
using System.Security.Cryptography;
using System.Text;

namespace UnknownClientless
{
    public class cMD5
    {
        public static string ConvertStringToMD5(string ClearText)
        {
            MD5 mD = MD5.Create();
            byte[] array = mD.ComputeHash(Encoding.ASCII.GetBytes(ClearText));
            StringBuilder stringBuilder = new StringBuilder();
            byte[] array2 = array;
            for (int i = 0; i < array2.Length; i++)
            {
                byte b = array2[i];
                stringBuilder.Append(b.ToString("X2"));
            }
            return stringBuilder.ToString().ToLower();
        }
        public static bool Equals(string one, string two)
        {
            bool flag = false;
            return cMD5.ConvertStringToMD5(one).ToLower() == two.ToLower() || flag;
        }
    }
}