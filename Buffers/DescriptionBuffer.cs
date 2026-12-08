// Holds the visual descriptions for the focused thing and the surroundings.
using System.Collections.Generic;
using SayTheSpire2.Descriptions;

namespace SayTheSpire2.Buffers;

/// <summary>One description per item: the focused thing first, then the surroundings.</summary>
public class DescriptionBuffer : Buffer
{
    public DescriptionBuffer() : base("description") { }

    /// <summary>Replaces the contents with whichever targets have a description.</summary>
    public void Bind(IEnumerable<DescriptionTarget?> targets)
    {
        Clear();
        foreach (var target in targets)
        {
            if (DescriptionLookup.Describe(target) is { } message)
                Add(message.Resolve());
        }
    }

    /// <summary>Drops the contents when the buffer is disabled.</summary>
    protected override void ClearBinding() => Clear();
}
