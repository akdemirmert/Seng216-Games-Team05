using UnityEngine;

// All that a LockedDoor needs to know about the one who wants to open it.
public interface IKeyMaster {
    int keyCount { get; set; }
    Vector2 pos { get; }
    int GetFacing();
}
