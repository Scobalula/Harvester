using System.Globalization;
using System.Text;

namespace Harvester;

internal sealed class FxLightBlock(string name, OrderedDictionary<string, string> fields)
{
    public string? Cookie
    {
        get
        {
            string? cookie = fields.GetValueOrDefault("def") ?? fields.GetValueOrDefault("lightDefName");
            return LightCookie.IsUsed(fields.GetValueOrDefault("PRIMARY_TYPE"), cookie) ? cookie : null;
        }
    }

    public string GetAssetName()
    {
        var order = new LinkedList<string>();
        var buckets = new Dictionary<ulong, LinkedListNode<string>>();
        ulong capacity = 8;
        foreach (string field in fields.Keys)
        {
            var node = new LinkedListNode<string>(field);
            PlaceNode(order, buckets, node, capacity);
            if ((ulong)order.Count > capacity)
            {
                capacity *= capacity < 512 ? 8UL : 2UL;
                buckets.Clear();
                for (int i = 0; i < order.Count; i++)
                {
                    node = order.First!;
                    order.RemoveFirst();
                    PlaceNode(order, buckets, node, capacity);
                }
            }
        }

        int hash = 5381;
        foreach (string field in order)
        {
            foreach (byte value in Encoding.UTF8.GetBytes(fields[field]))
            {
                int lower = value is >= (byte)'A' and <= (byte)'Z' ? value + 32 : value;
                hash = unchecked(hash * 33 + lower);
            }
        }

        return name.ToLowerInvariant() + hash.ToString(CultureInfo.InvariantCulture);
    }

    private static void PlaceNode(LinkedList<string> order, Dictionary<ulong, LinkedListNode<string>> buckets, LinkedListNode<string> node, ulong capacity)
    {
        ulong hash = 14695981039346656037;
        foreach (byte value in Encoding.UTF8.GetBytes(node.Value))
        {
            hash = unchecked((hash ^ value) * 1099511628211);
        }

        ulong bucket = (hash ^ (hash >> 32)) & (capacity - 1);
        if (buckets.TryGetValue(bucket, out var first))
        {
            order.AddBefore(first, node);
        }
        else
        {
            order.AddLast(node);
        }

        buckets[bucket] = node;
    }
}
