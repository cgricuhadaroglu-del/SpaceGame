namespace SpaceNext;

// A ready load belongs to exactly one of the shelf, carriage or courier.
// Never initialize the simulation inventory by reading RoomStores.Quantity
// from the renderer. Until first use the stores are filled to capacity.
internal readonly record struct RackLedger(float Quantity, int SlotInMotion)
{
    internal static RackLedger Read(float[]? stock, int room, int kind, int capacity, bool loading)
    {
        if (kind is < 1 or > 3 || room < 0 || capacity <= 0) return new(0, -1);
        int index = room * 3 + kind - 1;
        float amount = stock == null ? capacity :
            (uint)index < stock.Length && float.IsFinite(stock[index])
                ? Math.Clamp(stock[index], 0, capacity) : 0;
        return new(amount, loading && amount >= 1 ? (int)amount - 1 : -1);
    }

    // A partly assembled round remains in its own socket during withdrawal.
    internal float Fill(int seat) =>
        seat < 0 || seat == SlotInMotion ? 0 : Math.Clamp(Quantity-seat, 0, 1);

    // Six seats per cassette at most, with short final rows centered.
    internal static (float X, float Y, float Pitch) Seat(int capacity, int seat)
    {
        int row = seat / 6;
        int length = Math.Min(6, capacity - row * 6);
        float pitch = Math.Min(13.5f, 54f / length);
        return ((seat % 6 - (length-1)*.5f)*pitch, 30f+row*25f, pitch);
    }
}
