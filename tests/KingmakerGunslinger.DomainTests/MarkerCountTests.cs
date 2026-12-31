using System;
using System.Linq;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.DomainTests
{
    internal static class MarkerCountTests
    {
        private class Component { }
        private sealed class Marker : Component { }

        internal static void AgreesWithTheListItReplaces()
        {
            var one = new Marker();
            var two = new Marker();
            foreach (Component[] components in new[]
            {
                new Component[0], new Component[] { new Component() }, new Component[] { one }, new Component[] { null, new Component(), one },
                new Component[] { one, new Component(), two }, new Component[] { two, one, null }, new Marker[] { one, one }
            })
            {
                Marker[] expected = components.OfType<Marker>().ToArray();
                Marker first;
                Assertions.Equal(expected.Length, MarkerCount.Of(components, out first), "The number of markers.");
                Assertions.True(ReferenceEquals(expected.FirstOrDefault(), first), "The first marker in component order.");
            }
            Marker none;
            Assertions.Equal(0, MarkerCount.Of(null, out none), "A missing list has no marker.");
            Assertions.True(none == null, "A missing list yields no marker.");
        }

        internal static void EveryChangeShowsAtOnce()
        {
            var components = new Component[] { new Component(), null };
            Marker first;
            Assertions.Equal(0, MarkerCount.Of(components, out first), "No marker yet.");
            var marker = new Marker();
            components[1] = marker;
            Assertions.Equal(1, MarkerCount.Of(components, out first), "An added marker counts.");
            Assertions.True(ReferenceEquals(marker, first), "The added marker is returned.");
            components[0] = new Marker();
            Assertions.Equal(2, MarkerCount.Of(components, out first), "A duplicate is a defect that must be seen.");
            components[0] = components[1] = null;
            Assertions.Equal(0, MarkerCount.Of(components, out first), "A removed marker no longer counts.");
        }
    }
}
