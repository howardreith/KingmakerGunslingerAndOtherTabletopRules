using System;
using System.Reflection;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// How v0.0.221 found the weapon of an attack event: by member name, one name after the other. Written here once more from that
    /// release and sharing nothing with the product, so that it can contradict the direct read that replaced it.
    /// </summary>
    internal static class OriginalEventWeapon
    {
        private static readonly string[] Paths = { "RuleAttackWithWeapon.Weapon", "AttackWithWeapon.Weapon", "Attack.Weapon", "Reason.Rule.Weapon", "Reason.Event.Weapon" };

        internal static object Of(object ruleEvent)
        {
            if (ruleEvent == null) return null;
            foreach (string name in new[] { "Weapon", "m_Weapon" })
            {
                object found = Member(ruleEvent, name);
                if (found != null) return found;
            }
            foreach (string path in Paths)
            {
                object at = ruleEvent;
                foreach (string part in path.Split('.')) if (at != null) at = Member(at, part);
                if (at != null) return at;
            }
            return null;
        }

        private static object Member(object source, string name)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            for (Type type = source.GetType(); type != null; type = type.BaseType)
            {
                PropertyInfo property = type.GetProperty(name, flags);
                MethodInfo getter = property == null || property.GetIndexParameters().Length != 0 ? null : property.GetGetMethod(true);
                if (getter != null)
                {
                    try { return getter.Invoke(source, null); }
                    catch (TargetInvocationException) { return null; }
                }
                FieldInfo field = type.GetField(name, flags);
                if (field != null) return field.GetValue(source);
            }
            return null;
        }
    }
}
