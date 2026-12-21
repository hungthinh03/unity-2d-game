using UnityEngine;

namespace NordicPlatformer.Core
{
    // Stable ownership marker. Editor setup never adopts an unmarked object with the same name.
    [DisallowMultipleComponent]
    public sealed class SetupIdentity : MonoBehaviour { public string key; }
}
