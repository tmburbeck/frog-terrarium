using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>What kind of note an action's message makes: good news, a problem, or plain news.</summary>
    public enum NoteKind { Note = 0, Good = 1, Bad = 2 }

    /// <summary>
    /// The rules behind the menus' little signs (notes after an action, money floating off the counter),
    /// kept here, away from the drawing, so they can be tested. Presentation only: nothing here is saved.
    /// </summary>
    public static class UiFeedback
    {
        private static readonly string[] BadWords =
        {
            "Can't", "can't", "Cannot", "cannot", "Could not", "could not", "needs ", "research first", "No eggs",
            "nothing to", "Nothing to", "is empty", "Not enough", "not enough", "already", "isn't", "doesn't", "won't",
        };

        private static readonly string[] GoodStarts =
        {
            "Placed", "Laid", "Moved", "Removed", "Remade", "Saved", "Added", "Sold", "Refilled", "Rehomed", "Released",
            "Collected", "Brought", "Cleaned", "Researched", "Copied", "Deleted", "Switched", "The tank is now",
            "The tank now", "The back wall is now", "Contract done", "Named", "Registered", "Loaded", "Built", "Bought",
        };

        /// <summary>Sorts an action's message by its wording. Anything about a problem wins over good words.</summary>
        public static NoteKind Classify(string text)
        {
            if (string.IsNullOrEmpty(text)) return NoteKind.Note;
            foreach (var b in BadWords) if (text.IndexOf(b, StringComparison.Ordinal) >= 0) return NoteKind.Bad;
            foreach (var g in GoodStarts) if (text.StartsWith(g, StringComparison.Ordinal)) return NoteKind.Good;
            return NoteKind.Note;
        }

        /// <summary>Big moments get the little bell, not just the note.</summary>
        public static bool IsMilestone(string text) =>
            !string.IsNullOrEmpty(text) && Classify(text) == NoteKind.Good
            && (text.StartsWith("Researched", StringComparison.Ordinal) || text.StartsWith("Contract done", StringComparison.Ordinal)
                || text.StartsWith("The tank is now", StringComparison.Ordinal));

        /// <summary>Starts quickly and settles gently (ease-out cubic), for 0..1.</summary>
        public static float Ease(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            float u = 1f - t;
            return 1f - u * u * u;
        }
    }

    /// <summary>
    /// Watches the money and says when to show a "+$25" or "−$120" by the counter. Spending always shows;
    /// small earnings (a visitor's dollar) are added up until they reach <see cref="Smallest"/>, so the
    /// counter isn't always fizzing.
    /// </summary>
    public sealed class MoneyTally
    {
        public const double Smallest = 5.0;
        /// <summary>Spending less than this is saved up until it is worth showing.</summary>
        public const double SmallestSpend = 1.0;
        /// <summary>Earnings at least this big also chime.</summary>
        public const double ChimeFrom = 20.0;

        private double _last, _pending, _spent;
        private bool _started;

        /// <summary>Starts again from this much money, with nothing to show (a new or loaded game).</summary>
        public void Reset(double money)
        {
            _last = money;
            _pending = _spent = 0.0;
            _started = true;
        }

        /// <summary>
        /// Takes the money now. Returns the amount to show (negative for spending), or 0 if there's nothing
        /// to show yet.
        /// </summary>
        public double Update(double money)
        {
            if (!_started) { Reset(money); return 0.0; }
            double change = money - _last;
            _last = money;
            if (change < 0.0)
            {
                // Power and upkeep trickle out a cent at a time: wait until there's a whole dollar to show.
                _spent += change;
                if (_spent > -SmallestSpend) return 0.0;
                double paid = _spent;
                _spent = 0.0;
                return paid;
            }
            if (change <= 0.005) return 0.0;
            _pending += change;
            if (_pending < Smallest) return 0.0;
            double shown = _pending;
            _pending = 0.0;
            return shown;
        }
    }
}
