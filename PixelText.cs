using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sendev.SephiriaDps
{
    // Original 5x7 bitmap alphabet. No font binaries, textures or game assets bundled.
    internal sealed class PixelText : MaskableGraphic
    {
        private static readonly Dictionary<char,ulong> Glyph = new Dictionary<char,ulong>
        {
            ['0'] = 0x0E11131519110EUL,
            ['1'] = 0x040C040404040EUL,
            ['2'] = 0x0E11010204081FUL,
            ['3'] = 0x1E01010601011EUL,
            ['4'] = 0x02060A121F0202UL,
            ['5'] = 0x1F101E0101110EUL,
            ['6'] = 0x0610181E11110EUL,
            ['7'] = 0x1F010204080808UL,
            ['8'] = 0x0E11110E11110EUL,
            ['9'] = 0x0E11110F01020CUL,
            ['A'] = 0x0E11111F111111UL,
            ['B'] = 0x1E11111E11111EUL,
            ['C'] = 0x0F10101010100FUL,
            ['D'] = 0x1E11111111111EUL,
            ['E'] = 0x1F10101E10101FUL,
            ['F'] = 0x1F10101E101010UL,
            ['G'] = 0x0F10101711110FUL,
            ['H'] = 0x1111111F111111UL,
            ['I'] = 0x0E04040404040EUL,
            ['J'] = 0x0702020212120CUL,
            ['K'] = 0x11121418141211UL,
            ['L'] = 0x1010101010101FUL,
            ['M'] = 0x111B1515111111UL,
            ['N'] = 0x11191513111111UL,
            ['O'] = 0x0E11111111110EUL,
            ['P'] = 0x1E11111E101010UL,
            ['Q'] = 0x0E11111115120DUL,
            ['R'] = 0x1E11111E141211UL,
            ['S'] = 0x0F10100E01011EUL,
            ['T'] = 0x1F040404040404UL,
            ['U'] = 0x1111111111110EUL,
            ['V'] = 0x11111111110A04UL,
            ['W'] = 0x1111111515150AUL,
            ['X'] = 0x11110A040A1111UL,
            ['Y'] = 0x11110A04040404UL,
            ['Z'] = 0x1F01020408101FUL,
            ['a'] = 0x00000E010F110FUL,
            ['b'] = 0x1010161911111EUL,
            ['c'] = 0x00000F1010100FUL,
            ['d'] = 0x01010D1311110FUL,
            ['e'] = 0x00000E111F100FUL,
            ['f'] = 0x0609081C080808UL,
            ['g'] = 0x000F11110F010EUL,
            ['h'] = 0x10101619111111UL,
            ['i'] = 0x04000C0404040EUL,
            ['j'] = 0x0200060202120CUL,
            ['k'] = 0x10101214181412UL,
            ['l'] = 0x0C04040404040EUL,
            ['m'] = 0x00001A15151515UL,
            ['n'] = 0x00001619111111UL,
            ['o'] = 0x00000E1111110EUL,
            ['p'] = 0x00001E11111E10UL,
            ['q'] = 0x00000F11110F01UL,
            ['r'] = 0x00001619101010UL,
            ['s'] = 0x00000F100E011EUL,
            ['t'] = 0x08081C08080806UL,
            ['u'] = 0x0000111111130DUL,
            ['v'] = 0x00001111110A04UL,
            ['w'] = 0x0000111115150AUL,
            ['x'] = 0x0000110A040A11UL,
            ['y'] = 0x001111110F010EUL,
            ['z'] = 0x00001F0204081FUL,
            [' '] = 0x00000000000000UL,
            ['.'] = 0x00000000000C0CUL,
            ['·'] = 0x0000000C0C0000UL,
            ['/'] = 0x01010204081010UL,
            ['%'] = 0x19190204081313UL,
            ['-'] = 0x0000001F000000UL,
            ['#'] = 0x0A0A1F0A1F0A0AUL,
            [':'] = 0x000C0C000C0C00UL,
            ['_'] = 0x0000000000001FUL,
            ['?'] = 0x0E110102040004UL,
        };
        internal int DesignSize; internal int FixedCharacters;
        internal TextAnchor Alignment;
        internal Text Fallback;
        private string value = string.Empty;
        private bool bitmap = true;
        internal string text
        {
            get => value;
            set
            {
                value = value ?? string.Empty;
                if (this.value == value) return;
                this.value = value;
                bitmap = true;
                foreach (char c in value) if (!Glyph.ContainsKey(c)) { bitmap = false; break; }
                if (Fallback)
                {
                    Fallback.gameObject.SetActive(!bitmap);
                    if (!bitmap) { Fallback.text = value; Fallback.color = color; }
                }
                SetVerticesDirty();
            }
        }
        internal void Ink(Color ink)
        {
            color=ink;
            if(Fallback) Fallback.color=ink;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!bitmap || value.Length == 0) return;
            var r = rectTransform.rect;
            float scale = canvas ? canvas.scaleFactor : 1;
            float max = Mathf.Min(DesignSize / 7f, r.height / 7f);
            int count=Math.Min(value.Length, Math.Max(0,Mathf.FloorToInt((r.width*scale+1)/6)));
            if(count==0) return;
            int cells = count * 6 - 1;
            int layoutCells = FixedCharacters > 0 ? FixedCharacters * 6 - 1 : cells;
            if (FixedCharacters > 0)
            {
                count=value.Length;
                cells=count*6-1;
            }
            max = Mathf.Min(max, r.width / layoutCells);
            float rounded = Mathf.Floor(max * scale) / scale;
            float px = rounded > 0 ? rounded : max;
            float width = cells*px;
            float x = Alignment == TextAnchor.MiddleRight ? r.xMax - width : r.xMin;
            float y = r.center.y + 3.5f*px;
            x = Mathf.Round(x*scale)/scale;
            y = Mathf.Round(y*scale)/scale;
            for(int i=0; i<count; i++,x+=6*px)
            {
                var bits=Glyph[value[i]];
                for(int row=0; row<7; row++)
                {
                    int pattern=(int)(bits>>(8*(6-row)))&31;
                    for(int col=0; col<5; col++)
                    {
                        if((pattern & (16>>col))==0) continue;
                        int start=col;
                        while(col+1<5 && (pattern & (16>>(col+1)))!=0) col++;
                        Quad(vh,x+start*px,y-row*px,x+(col+1)*px,y-(row+1)*px);
                    }
                }
            }
        }
        private void Quad(VertexHelper vh,float x0,float y0,float x1,float y1)
        {
            int n=vh.currentVertCount;
            Color32 tint=color;
            vh.AddVert(new Vector3(x0,y0),tint,Vector2.zero);
            vh.AddVert(new Vector3(x1,y0),tint,Vector2.zero);
            vh.AddVert(new Vector3(x1,y1),tint,Vector2.zero);
            vh.AddVert(new Vector3(x0,y1),tint,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
            vh.AddTriangle(n,n+2,n+3);
        }
    }
}