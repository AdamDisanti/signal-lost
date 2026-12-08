using UnityEngine;

namespace SignalLost
{
    /// <summary>
    /// Moves a CharacterController only while it is switched on (12-07). The player turns its own off while held by a boss
    /// and in cheat flight, and Unity logs "CharacterController.Move called on inactive controller" every time something
    /// (wind, mud, a slow, a shove) pushes it then. In the root namespace so every SignalLost script can use it.
    /// </summary>
    public static class BodyMoves
    {
        public static CollisionFlags MoveIfActive(this CharacterController body, Vector3 motion) =>
            body != null && body.enabled && body.gameObject.activeInHierarchy ? body.Move(motion) : CollisionFlags.None;
    }
}
