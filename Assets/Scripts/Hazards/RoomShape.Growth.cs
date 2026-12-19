namespace Convergence.Hazards
{
    /// <summary>
    /// ROOMS THAT GROW WITHIN A PLACE (Tuning.Rooms.Grow*; the user's pick, round dress1): early in a
    /// place's stretch the room is narrower - cell columns on the west and east walled, which the
    /// open edges turn into lip over the void - and it widens floor by floor to the full room.
    /// </summary>
    public sealed partial class RoomShape
    {
        /// <summary><paramref name="room"/> (null is the open rectangle) with <paramref name="trim"/>
        /// cell columns walled at each side - or the room unchanged where growth does not apply or
        /// the trimmed room would break its own rules.</summary>
        public static RoomShape Grown(RoomShape room, int trim)
        {
            if (!Core.Tuning.Rooms.Grow || trim <= 0) return room;
            if (room != null && (room.Tiers != null || room.Dais)) return room;
            if (room != null)
                foreach (var l in room.Landmarks)
                    if (l.Col < trim + 1 || l.Col + l.W > Cols - trim - 1) return room;

            var g = new string[Rows];
            for (int r = 0; r < Rows; r++)
            {
                var row = room != null ? room.Grid[r].ToCharArray() : new string('.', Cols).ToCharArray();
                for (int c = 0; c < trim; c++) { row[c] = '#'; row[Cols - 1 - c] = '#'; }
                g[r] = new string(row);
            }
            if (Validate(g) != null) return room;
            return room != null ? new RoomShape(room.Name, g, room.Lake, room.Landmarks, room.Dais, room.Tiers)
                                : new RoomShape("open", g);
        }
    }
}
