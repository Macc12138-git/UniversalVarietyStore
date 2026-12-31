using System.Collections.Generic;
using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class WirePort : MonoBehaviour
    {
        private const int Limit = 2;
        private readonly List<WireLink> outputs = new(Limit);
        private int roundRobin;

        internal bool Full => outputs.Count == Limit;

        internal bool ConnectsTo(GridEntity site)
        {
            foreach (var link in outputs)
                if (link.To == site) return true;
            return false;
        }

        internal void SetConnected(WireLink link, bool connected)
        {
            if (connected) outputs.Add(link);
            else outputs.Remove(link);
            roundRobin = 0;
        }

        internal GridEntity NextTarget(PayloadKind payload)
        {
            for (int i = 0; i < outputs.Count; i++)
            {
                var target = outputs[roundRobin].To;
                roundRobin = (roundRobin + 1) % outputs.Count;
                if (target.Kind == CardKind.Warehouse || target.CanAccept(payload)) return target;
            }
            return null;
        }
    }
}
