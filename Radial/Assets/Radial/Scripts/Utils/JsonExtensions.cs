using UnityEngine;

namespace Radial.Radial.Scripts.Utils
{
    public static class JsonExtensions
    {
        public static string ToJson(this object value) => JsonUtility.ToJson(value);

        public static T Deserialize<T>(this string json) => JsonUtility.FromJson<T>(json);
    }
}
