namespace VaskoKeyGlow;

public enum Finger
{
    None,
    LPinky, LRing, LMiddle, LIndex,
    Thumb,
    RIndex, RMiddle, RRing, RPinky
}

/// <summary>Форма клавиши Enter: ansi — широкая (по умолчанию), iso — Г-образная, big — прямоугольная на два ряда.</summary>
public enum EnterStyle { Ansi, Iso, Big }

public sealed class KeyDef
{
    public required int Vk { get; init; }
    public required float Width { get; init; } // в юнитах клавиши
    public required Finger Finger { get; init; }
    public string Fallback { get; init; } = "";
    public bool IsModifier { get; init; }
    public int RowSpan { get; init; } = 1;     // 2 — клавиша на два ряда (big Enter)
    public bool LShape { get; init; }          // Г-образный Enter (ISO)
}

public static class Vk
{
    public const int BACK = 0x08, TAB = 0x09, RETURN = 0x0D, SHIFT = 0x10, CONTROL = 0x11, MENU = 0x12,
        CAPITAL = 0x14, SPACE = 0x20,
        LSHIFT = 0xA0, RSHIFT = 0xA1, LCONTROL = 0xA2, RCONTROL = 0xA3, LMENU = 0xA4, RMENU = 0xA5,
        LWIN = 0x5B, RWIN = 0x5C, APPS = 0x5D,
        D0 = 0x30, D1 = 0x31, D2 = 0x32, D3 = 0x33, D4 = 0x34, D5 = 0x35, D6 = 0x36, D7 = 0x37, D8 = 0x38, D9 = 0x39,
        A = 0x41, B = 0x42, C = 0x43, D = 0x44, E = 0x45, F = 0x46, G = 0x47, H = 0x48, I = 0x49, J = 0x4A,
        K = 0x4B, L = 0x4C, M = 0x4D, N = 0x4E, O = 0x4F, P = 0x50, Q = 0x51, R = 0x52, S = 0x53, T = 0x54,
        U = 0x55, V = 0x56, W = 0x57, X = 0x58, Y = 0x59, Z = 0x5A,
        OEM_1 = 0xBA, OEM_PLUS = 0xBB, OEM_COMMA = 0xBC, OEM_MINUS = 0xBD, OEM_PERIOD = 0xBE,
        OEM_2 = 0xBF, OEM_3 = 0xC0, OEM_4 = 0xDB, OEM_5 = 0xDC, OEM_6 = 0xDD, OEM_7 = 0xDE, OEM_102 = 0xE2;
}

public static class KeyboardModel
{
    private static KeyDef K(int vk, float w, Finger f, string fallback = "", bool mod = false) =>
        new() { Vk = vk, Width = w, Finger = f, Fallback = fallback, IsModifier = mod };

    /// <summary>Строит строки клавиш. iso102 добавляет OEM_102 между левым Shift и Z.</summary>
    public static List<List<KeyDef>> Build(bool iso102, EnterStyle enterStyle)
    {
        var row2 = new List<KeyDef>
        {
            K(Vk.TAB, 1.5f, Finger.LPinky, "Tab", true),
            K(Vk.Q, 1, Finger.LPinky, "Q"), K(Vk.W, 1, Finger.LRing, "W"),
            K(Vk.E, 1, Finger.LMiddle, "E"), K(Vk.R, 1, Finger.LIndex, "R"),
            K(Vk.T, 1, Finger.LIndex, "T"), K(Vk.Y, 1, Finger.RIndex, "Y"),
            K(Vk.U, 1, Finger.RIndex, "U"), K(Vk.I, 1, Finger.RMiddle, "I"),
            K(Vk.O, 1, Finger.RRing, "O"), K(Vk.P, 1, Finger.RPinky, "P"),
            K(Vk.OEM_4, 1, Finger.RPinky, "["), K(Vk.OEM_6, 1, Finger.RPinky, "]"),
        };
        var row3 = new List<KeyDef>();

        switch (enterStyle)
        {
            case EnterStyle.Ansi:
                row2.Add(K(Vk.OEM_5, 1.5f, Finger.RPinky, "\\"));
                row3.Add(K(Vk.CAPITAL, 1.75f, Finger.LPinky, "Caps", true));
                AddHomeLetters(row3);
                row3.Add(K(Vk.RETURN, 2.25f, Finger.RPinky, "Enter", true));
                break;

            case EnterStyle.Iso:
                // Г-образный Enter: верх нависает над правым краем ряда 3, \ переезжает в ряд 3
                row3.Add(K(Vk.CAPITAL, 1.75f, Finger.LPinky, "Caps", true));
                AddHomeLetters(row3);
                row3.Add(K(Vk.OEM_5, 1, Finger.RPinky, "\\"));
                row3.Add(new KeyDef
                {
                    Vk = Vk.RETURN, Width = 1.25f, Finger = Finger.RPinky,
                    Fallback = "Enter", IsModifier = true, LShape = true,
                });
                break;

            case EnterStyle.Big:
                // Большой прямоугольный Enter на два ряда (ряды 2–3), \ переезжает в ряд 3
                row2.Add(new KeyDef
                {
                    Vk = Vk.RETURN, Width = 1.5f, Finger = Finger.RPinky,
                    Fallback = "Enter", IsModifier = true, RowSpan = 2,
                });
                row3.Add(K(Vk.CAPITAL, 1.5f, Finger.LPinky, "Caps", true));
                AddHomeLetters(row3);
                row3.Add(K(Vk.OEM_5, 1, Finger.RPinky, "\\"));
                break;
        }

        var rows = new List<List<KeyDef>>
        {
            new()
            {
                K(Vk.OEM_3, 1, Finger.LPinky, "`"),
                K(Vk.D1, 1, Finger.LPinky, "1"), K(Vk.D2, 1, Finger.LRing, "2"),
                K(Vk.D3, 1, Finger.LMiddle, "3"), K(Vk.D4, 1, Finger.LIndex, "4"),
                K(Vk.D5, 1, Finger.LIndex, "5"), K(Vk.D6, 1, Finger.RIndex, "6"),
                K(Vk.D7, 1, Finger.RIndex, "7"), K(Vk.D8, 1, Finger.RMiddle, "8"),
                K(Vk.D9, 1, Finger.RRing, "9"), K(Vk.D0, 1, Finger.RPinky, "0"),
                K(Vk.OEM_MINUS, 1, Finger.RPinky, "-"), K(Vk.OEM_PLUS, 1, Finger.RPinky, "="),
                K(Vk.BACK, 2, Finger.RPinky, "⌫", true),
            },
            row2,
            row3,
        };

        var row4 = new List<KeyDef> { K(Vk.LSHIFT, iso102 ? 1.25f : 2.25f, Finger.LPinky, "Shift", true) };
        if (iso102) row4.Add(K(Vk.OEM_102, 1, Finger.LPinky, "\\"));
        row4.AddRange(new[]
        {
            K(Vk.Z, 1, Finger.LPinky, "Z"), K(Vk.X, 1, Finger.LRing, "X"),
            K(Vk.C, 1, Finger.LMiddle, "C"), K(Vk.V, 1, Finger.LIndex, "V"),
            K(Vk.B, 1, Finger.LIndex, "B"), K(Vk.N, 1, Finger.RIndex, "N"),
            K(Vk.M, 1, Finger.RIndex, "M"), K(Vk.OEM_COMMA, 1, Finger.RMiddle, ","),
            K(Vk.OEM_PERIOD, 1, Finger.RRing, "."), K(Vk.OEM_2, 1, Finger.RPinky, "/"),
            K(Vk.RSHIFT, 2.75f, Finger.RPinky, "Shift", true),
        });
        rows.Add(row4);

        rows.Add(new()
        {
            K(Vk.LCONTROL, 1.25f, Finger.None, "Ctrl", true),
            K(Vk.LWIN, 1.25f, Finger.None, "Win", true),
            K(Vk.LMENU, 1.25f, Finger.None, "Alt", true),
            K(Vk.SPACE, 6.25f, Finger.Thumb, "", true),
            K(Vk.RMENU, 1.25f, Finger.None, "Alt", true),
            K(Vk.RWIN, 1.25f, Finger.None, "Win", true),
            K(Vk.APPS, 1.25f, Finger.None, "Menu", true),
            K(Vk.RCONTROL, 1.25f, Finger.None, "Ctrl", true),
        });

        return rows;
    }

    private static void AddHomeLetters(List<KeyDef> row3)
    {
        row3.AddRange(new[]
        {
            K(Vk.A, 1, Finger.LPinky, "A"), K(Vk.S, 1, Finger.LRing, "S"),
            K(Vk.D, 1, Finger.LMiddle, "D"), K(Vk.F, 1, Finger.LIndex, "F"),
            K(Vk.G, 1, Finger.LIndex, "G"), K(Vk.H, 1, Finger.RIndex, "H"),
            K(Vk.J, 1, Finger.RIndex, "J"), K(Vk.K, 1, Finger.RMiddle, "K"),
            K(Vk.L, 1, Finger.RRing, "L"), K(Vk.OEM_1, 1, Finger.RPinky, ";"),
            K(Vk.OEM_7, 1, Finger.RPinky, "'"),
        });
    }

    /// <summary>Приглушённые цвета зон пальцев.</summary>
    public static Color FingerColor(Finger f) => f switch
    {
        Finger.LPinky or Finger.RPinky => Color.FromArgb(228, 168, 168),
        Finger.LRing or Finger.RRing => Color.FromArgb(238, 208, 150),
        Finger.LMiddle or Finger.RMiddle => Color.FromArgb(188, 219, 164),
        Finger.LIndex or Finger.RIndex => Color.FromArgb(166, 202, 232),
        Finger.Thumb => Color.FromArgb(206, 196, 228),
        _ => Color.FromArgb(196, 196, 196),
    };
}
