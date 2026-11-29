using System.Collections.Generic;

namespace Act4Placeholder;

// Read-only restoration logic needs no game UI, save serialization or logger.
internal static class BookChoiceRestoration
{
    internal static bool Restore(string? key,IReadOnlyDictionary<string,int> choices)
    {
        if(string.IsNullOrWhiteSpace(key) || !choices.TryGetValue(key,out int bitmask))return false;
        Apply(bitmask);return true;
    }
    internal static void Apply(int bitmask)
    {
        // Retain the existing lowest-set-bit policy for stale multi-book flags.
        if(bitmask!=0 && (bitmask & (bitmask-1))!=0)bitmask &= -bitmask;
        Act4Settings.HolyBookChosen=(bitmask & 1)!=0;
        Act4Settings.ShadowBookChosen=(bitmask & 2)!=0;
        Act4Settings.SilverBookChosen=(bitmask & 4)!=0;
        Act4Settings.CursedBookChosen=(bitmask & 8)!=0;
    }
}
