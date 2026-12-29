using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Spells.BlackTentacles;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The one decision behind the action bar, the reason it shows, the end of an order and the order itself. An ability is edited
    /// inside the same component array, as another mod could do, and the very next question has to see it.
    /// </summary>
    internal static class HeldHandsTests
    {
        // A component, an action or a list of them.
        private sealed class Part { internal string Kind; internal List<object> Inside = new List<object>(); }
        private sealed class Ability { internal object[] Parts; }

        private sealed class Game : IHeldHandsGame<Ability>
        {
            internal bool Held = true, BothHands = true;
            internal int Read;
            public bool UserHeld(Ability ability) { return Held; }
            public bool WeaponNeedsBothHands(Ability ability) { return BothHands; }
            public IReadOnlyList<object> Components(Ability ability) { Read++; return ability.Parts; }
            public bool Loads(object component) { return component != null && ((Part)component).Kind == "load"; }
            public bool Strikes(object part) { return ((Part)part).Kind == "strike"; }
            public IReadOnlyList<object> Inside(object part) { return ((Part)part).Inside; }
        }

        // An order as the engine runs it: offered, given, asked before every step, and asked once more before it pays and acts.
        private sealed class Order
        {
            internal int Paid;
            internal string Run(Game game, Ability ability, Action beforeStart = null, Action beforeActing = null)
            {
                if (HeldHands.Refusal(game, ability) != HandsRefusal.None) return "not offered: " + HeldHands.Refusal(game, ability);
                if (beforeStart != null) beforeStart();
                if (HeldHands.Refusal(game, ability) != HandsRefusal.None) return "ended before it starts";
                if (beforeActing != null) beforeActing();
                if (HeldHands.Refusal(game, ability) != HandsRefusal.None) return "ended before it acts";
                Paid++;
                return "done";
            }
        }

        private static Part Made(string kind, params object[] inside) { return new Part { Kind = kind, Inside = inside.ToList() }; }

        internal static void AnEditInPlaceCountsAtOnce()
        {
            // The two edits: a component replaced in the array, and an action replaced deep inside an unchanged component.
            Part condition = Made("condition", Made("list", Made("harmless")));
            var loading = new Ability { Parts = new object[] { null, Made("load") } };
            var nested = new Ability { Parts = new object[] { Made("run", Made("list", condition)) } };
            object[] array = loading.Parts, same = nested.Parts;
            var actions = (Part)condition.Inside[0];
            var rows = new[]
            {
                new { Name = "loading", Ability = loading, Refusal = HandsRefusal.Loading, Forbid = (Action)(() => array[1] = Made("load")), Allow = (Action)(() => array[1] = Made("harmless")) },
                new { Name = "nested strike", Ability = nested, Refusal = HandsRefusal.Weapon, Forbid = (Action)(() => actions.Inside[0] = Made("strike")), Allow = (Action)(() => actions.Inside[0] = Made("harmless")) },
            };
            foreach (var row in rows)
            {
                var game = new Game();
                var order = new Order();
                row.Forbid();
                Assertions.Equal(row.Refusal, HeldHands.Refusal(game, row.Ability), row.Name + ": refused");
                row.Allow();
                Assertions.Equal("done", order.Run(game, row.Ability), row.Name + ": legal the moment it is edited, so it is offered, started and carried out");
                Assertions.Equal(1, order.Paid, row.Name + ": paid once");
                row.Forbid();
                Assertions.Equal("not offered: " + row.Refusal, order.Run(game, row.Ability), row.Name + ": the other way round");
                row.Allow();
                Assertions.Equal("ended before it starts", order.Run(game, row.Ability, row.Forbid), row.Name + ": edited after it was given");
                row.Allow();
                Assertions.Equal("ended before it acts", order.Run(game, row.Ability, null, row.Forbid), row.Name + ": edited after it was started");
                Assertions.Equal(1, order.Paid, row.Name + ": no refusal has a price");
                row.Allow();
                Assertions.Equal("done", order.Run(game, row.Ability, () => { row.Forbid(); row.Allow(); }), row.Name + ": a passing edit ends nothing");
            }
            Assertions.True(ReferenceEquals(array, loading.Parts) && ReferenceEquals(same, nested.Parts), "the arrays were never replaced");
        }

        internal static void OnlyAHeldUserIsLookedAt()
        {
            var both = new Ability { Parts = new object[] { Made("run", Made("list", Made("strike"))), Made("load") } };
            var free = new Game { Held = false };
            Assertions.Equal(HandsRefusal.None, HeldHands.Refusal(free, both), "a free creature uses anything");
            Assertions.Equal(0, free.Read, "and its ability is not even read");
            Assertions.Equal(HandsRefusal.None, HeldHands.Refusal(free, null), "no ability");
            var held = new Game();
            Assertions.Equal(HandsRefusal.Loading, HeldHands.Refusal(held, both), "loading is the first reason");
            both.Parts[1] = null;
            Assertions.Equal(HandsRefusal.Weapon, HeldHands.Refusal(held, both), "then the strike");
            held.BothHands = false;
            Assertions.Equal(HandsRefusal.None, HeldHands.Refusal(held, both), "which one hand can make with a light weapon");
            both.Parts[1] = Made("load");
            Assertions.Equal(HandsRefusal.Loading, HeldHands.Refusal(held, both), "but loading takes two with any gun");
            Assertions.Equal(HandsRefusal.None, HeldHands.Refusal(held, new Ability()), "an ability without components");

            // Six levels below the component are read, as in v0.0.221. A part that contains itself ends there too.
            held.BothHands = true;
            for (int depth = 0; depth <= 8; depth++)
            {
                object part = Made("strike");
                for (int level = 0; level < depth; level++) part = Made("list", part);
                Assertions.Equal(depth <= 6 ? HandsRefusal.Weapon : HandsRefusal.None, HeldHands.Refusal(held, new Ability { Parts = new[] { part } }), depth + " levels down");
            }
            Part self = Made("list");
            self.Inside.Add(self);
            Assertions.Equal(HandsRefusal.None, HeldHands.Refusal(held, new Ability { Parts = new object[] { self } }), "a loop ends");
        }
    }
}
