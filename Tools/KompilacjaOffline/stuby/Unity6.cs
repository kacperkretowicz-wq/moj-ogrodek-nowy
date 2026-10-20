// Unity 6 APIs missing from the 2021.3 reference assemblies (offline type-check only).
namespace UnityEngine
{
    public struct EntityId : System.IEquatable<EntityId> { public bool Equals(EntityId o) => true; public override int GetHashCode() => 0; public static implicit operator int(EntityId e) => 0; }
    public static class Unity6Stub { public static EntityId GetEntityId(this Object o) => default; }
}
