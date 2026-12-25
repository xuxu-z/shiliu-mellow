using System;
using System.Windows;
using System.Windows.Media;

sealed partial class Sixteen {
    // Coordinates registered on the eye line of the straightened portrait (four pixels/unit).
    public double curious, doubtful, lazy, react;
    const string dark="#382E31";
    // Her right chin is slate. Compensate for the world-space chase flip,
    // keeping the edge directly below the moving philtrum.
    void ChinPatch(){
        T(SnoutShift*.31,-1.4*joy);S(mirror?-1:1,1);
        A("M-26 46 Q-20 41 -14 38 L-16 37 Q-8 39 -3 35 L0 33 L1 37 L2 36 L1 40 L2.1 39 L1 45 L-2 53 H-29Z",fur);
        A("M1 43 L1 39 L3 41 L2 37 Q9 40 14 38 L26 43 L24 55 H0Z",white);
        if(Pencil)A("M-14 40 L-11 38 M-9 43 L-7 40 M-4 42 L-3 39 M0 43 L-.4 41",null,"#87EBE5DB",.63);
        Pop(2);
    }
    void Head(){BrushFace();}
}
