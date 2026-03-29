namespace World
{
    /// <summary>
    /// Implemented by room-local objects that need to persist state
    /// (breakable walls, chests, triggered events).
    /// </summary>
    public interface IRoomSaveable
    {
        string ObjectID { get; }
        void RestoreFromRoomState(RoomState state);
    }
}
