using System.Collections.Generic;

namespace CadToolbox.PlotStyles
{
    /// <summary>预置打印样式（CTB），由用户 Trendzone 打印线型改名内置。
    /// 以 base64 嵌入程序集，一键安装时写出 .ctb 到 CAD 打印样式目录。</summary>
    public class EmbeddedPlotStyle
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Base64 { get; set; }
    }

    public static class EmbeddedPlotStyles
    {
        public static readonly List<EmbeddedPlotStyle> All = new List<EmbeddedPlotStyle>
        {
            new EmbeddedPlotStyle
            {
                Name = "丢丢-A1细线",
                Description = "A1 细线版（推荐）：黄0.53/白0.40/绿0.35/红0.25/蓝0.18，灰淡显",
                Base64 =
                    "UElBRklMRVZFUlNJT05fMi4wLENUQlZFUjEsY29tcHJlc3MNCnBtemxpYmNvZGVj038qXwo6AQCICwAAeNrtnVtr5OgVRfPsX2EG" +
                    "coU0Okf3h3oIYZJA5ikXCIRQVNs1mQrlKmOXOzhh/vtI3V2fznj32eB5sTG7ofkslZDk5Xa1Vumyrrf3V3e729PueFh9dbG52q1P" +
                    "m/f77XrzYbPbz1+t/vaXv399cX+1mWZ+u7k6He9W9q662Nze7h/PM/7wu2/++vXF1cP96Xiz3u8O2/9ud//+7rS+3t3f7jeP64fD" +
                    "7nS/qi5u98fT+v70uN/+/+Kymv5eHjY329VXvz/uj3drm6b3x2lDu/9tr9dPX7n+0Y5eXl7Nr6x+a5XXjVXWd9O8m+P1dv2lFz7O" +
                    "W98e97urx1U7zbj97vF+N21qfbs9rA8PN++3d9P+XV5+2N2dHn48u59mT5vebg8rq+Zl5m/wdnM6be8O6/tpX1fVu/bz7NPj7XZV" +
                    "z7u7ud5M+/phuy6zP3L8tNgnPB/X/O1uv/+EZNXX0/T2cP15spmm/nPcHT5PTpv4/uLSnkLzFJq/TWjmz6fmT6nVKbX6bVIbnw+t" +
                    "fgqtSaE1b/Sf2vOhNU+htSm09m1Ca58PrX0KrUuhdW8T2k94T+ueQutTaP0b/fWsnk+tf0ptSKkNL0ltWKh17Qu/pw1PmY0ps1G/" +
                    "np+hjXB0W+WHt5X+/zwf36IVEC0wcTtzAzGw3AzMxe3MDdTAcjewWtzO3MAOLNcDkx8UbiAIlhuCteJ25gaOYLkkWCduZ26gCZZ7" +
                    "gvXiduYGomC5KdggbmduIAuW24KN4nbmBr7guS+4fKF8sgu+4LkvuOkj8QIOzySQUwkShsINhMFzYXAJQ+EGwuC5MLiEoXADYfBc" +
                    "GFzCULiBMHguDC5hKNxAGDwXBpcwFG4gDJ4Lg0sYCjcQBs+FwSUMhRsIQ50LQy1hKFc1gDDUuTDUOsFQuIEv1Lkv1PKFwg2vPSIX" +
                    "H8kXCjfwhTr3hVq+ULiBL9S5L9TyhcINfKHOfaGWLxRu4At17gu1fKFwA1+oc1+o5QuFG/hCnftCLV8o3MAXmtwXmkoflJcrekEY" +
                    "mlwYGglD4QbC0OTC0EgYCjcQhiYXhkbCULjh/QrkhgUJQ+EGwtDkwtBIGAo3EIYmF4ZGwlC4gTA0uTA0EobCDYShyYWhkTAUbiAM" +
                    "TS4MjYShcANhaHNhaHWCodzMBr7Q5r7QyhcKN/CFNveFVr5QuIEvtLkvtPKFwg18oc19oZUvFG54izO5x1m+ULiBL7S5L7TyhcIN" +
                    "fKHNfaGVLxRu4Att7gutfKFwA19oc19o5QuFG/hCl/tCJ18oz3EAX+hyX+jkC4Ub+EKX+0InXyjcwBe63Bc6+ULhBr7Q5b7QyRcK" +
                    "N/CFLveFTr5QuOFTkchjkeQLhRv4Qpf7QidfKNzAF7rcFzr5QuEGvtDlvtDJFwo38IU+94VevlCeYAa+0Oe+0MsXCjfwhT73hV6+" +
                    "ULiBL/S5L/TyhcINfKHPfaGXLxRu4At97gu9fKFwA1/oc1/o5QuFGz5IlTxJVb5QuIEv9Lkv9PKFwg18oc99oZcvFG7gC0PuC4N8" +
                    "oTy9F3xhyH1hkC8UbuALQ+4Lg3yhcANfGHJfGOQLhRv4wpD7wiBfKNzAF4bcFwb5QuEGvjDkvjDIFwo38IUh94VBvlC4YXqBtBfk" +
                    "C4Ub+MKQ+8IgXyjcwBfG3BdG+UIJV4AvjLkvjPKFwg18Ycx9YZQvFG7gC2PuC6N8oXADXxhzXxjlC4Ub+MKY+8IoXyjcwBfG3BdG" +
                    "+ULhBr4w5r4wyhcKN/CFMfeFUb5QuGGujfTa5AuF2xeKbSzZJmNYmm0YbatIta2SNCzosNtWkXBbJW9Y0GG6rSLttkrqsKDDeltF" +
                    "8m2V7GFBhwG3ihTcKgnEgg4bbhWJuFVyiAUdZtwq0nGrpBELOiy5VSTlVskkFnQYc6tIza2STCzo0CZYAFoF6FAy/kICmjWgZRML" +
                    "OrQJloFWBzqgQ5tgJWiloAM6tAkWg1YNOqBDm2A9aAWhAzq0CZaEVhM6oEObYFVoZaEDOrQJFoZWGTqgQ5tgbWjFoQM6tAmShzb1" +
                    "oRd0GIg2Uog2l00s6NAmSCPaFIkO6NAmSCba1IkO6NAmSCnalIoO6NAmSCzaVIsO6NAmSC/aFIwO6NAmSDLa1IwO6NAmSDXalI0O" +
                    "6NAmSDjaVI4O6NAmSDvaFI9e0GE92kg+2tSPDujQJkhB2pSQDujQJkhE2lSRDujQJkhH2hSSDujQJkhK2tSSDujQJkhN2pSTDujQ" +
                    "JkhQ2lSUDujQJkhT2hSVDujQJkhW2tSVDujQJkhZ2hrZREGHaWkjbWlTXDqgQ5sgeWlTXzqgQ5sghWlTYjqgQ5sgkWlTZTqgQ5sg" +
                    "nWlTaDqgQ5sgqWlTazqgQ5sgtWlTbjqgQ5sgwWlTcTqgQ5sgzWlTdDqgQ5sg2WlTd3pBh+FpI+VpU3o6oEObIPFpU306oEObIP1p" +
                    "U4A6oEObIAlqU4M6oEObIBVqU4Y6oEObICFqU4k6oEObIC1qU4w6oEObIDlqU486oEObIEVqU5I6oEObIFFqU5V6QYdZaiNdalOY" +
                    "OqBDmyBpalObOqBDmyB1alOeOqBDmyCBalOhOqBDmyCNanurkerup6BDmyCZalOnOqBDmyClalOqOqBDmyCxalOtOqBDmyC9alOw" +
                    "OqBDmyDJalOzekGH0Woj1WpTtjqgQ5sg4WpTuTqgQ5sg7WpTvDqgQ5sg+WpTvzqgQ5sgBWtTwjqgQ5sgEWtTxTqgQ5sgHWtTyDqg" +
                    "Q5sgKWtTyzqgQ5sgNWtTzjqgQ5sgQWtT0XpBh0lrI01rU9Q6oEObIFlrU9c6oEObIGVrU9o6oEObIHFrU906oEObIH1rU+A6oEOb" +
                    "IIlrU+M6oEObIJVrU+Y6oEObIKFrU+k6oEObIK1rU+w6oEObILlrU+96QYfBayPFa1PyOqBDmyDRa1P1OqBDmyDda1P4OqBDmyDp" +
                    "a1P7OqBDmyD1a1P+OqBDmyABbFMBO6BDmyANbFMEO6BDmyAZbFMHO6BDmyAlbFMKO6ADm3DSwna1sAs6xxa2kxa2q4Ud0Bmic4JO" +
                    "NrGgc0RXE3SyiQVdjegagk42saBrEF1L0MkmFnQtousIOtnEgq5DdD1BJ5tY0PWIbiDoZBMLugHRjQSdbGJBhzZBWtiuFvaCDlvY" +
                    "TlrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2QVrY" +
                    "rhZ2QIc2QVrYrhb2gg5b2E5a2K4WdkCHNkFa2K4WdkCHNkFa2K4WdkCHNkFa2K4WdkCHNkFa2K4WdkCHNkFa2K4WdkCHNkFa2K4W" +
                    "dkCHNkFa2K4WdkCHNkFa2K4WdkCHNkFa2K4W9oIOW9hOWtiuFnZAhzZBWtiuFnZAhzZBWtiuFnZAhzZBWtiuFnZAhzZBWtiuFnZA" +
                    "hzZBWtiuFnZAhzZBWtiuFnZAhzZBWtiuFnZAhzZBWtiuFnZAhzZBWtiuFvaCDlvYTlrYrhZ2QIc2QVrYrhZ2QIc2QVrYrhZ2QIc2" +
                    "QVrYrhZ2QIc2QVrYrhZ2QIc2QVrY/mpa2O3Lk0OZIClsfzUp7FdADl2ClLBdJeyADl2ClLBdJeyADl2ClLD91ZSw+xcnhyFsJyFs" +
                    "fzUh7O7lyaFJkA62v5oO9isghyJBMtj+ajLYw8uTQ48gFWx/NRXslz8uwQi2kwi2v9kItj+b3fcXVw/3p+PNelnN+rR5v99OQKtp" +
                    "R+Y71W0e+6r8ufzVP3/+i3/88k/9n7+p//WbP1a/nn4C8yLTIUs9jdPeNvMwbbydx2kN3TxOB4P9NE77OMzDNHucxmkpmzc0nyiy" +
                    "eUvTXtq8utn1rP7EwuYVzu8UNq+xmwtU8zi/Mq+ynx/7OI3D/MCWaRznWy1X9q6aL5Kex26+vmH6wudPJqexmY8qpnGOK3u78o9L" +
                    "dtNoNhH52Q8hBxje"
            },
            new EmbeddedPlotStyle
            {
                Name = "丢丢-A1",
                Description = "A1 原版粗线：黄0.90/白0.60/绿0.53，线条偏粗",
                Base64 =
                    "UElBRklMRVZFUlNJT05fMi4wLENUQlZFUjEsY29tcHJlc3MNCnBtemxpYmNvZGVjbpWlcAs6AQCRCwAAeNrtnVtr5OgVRfPsX2EG" +
                    "coU0Okf3h3oIYZJA5ikXGBhCUW3XZCqUXYVd3cEJ898jdbc/nfHus8FNwKbYDc1nqYQkL7ertUqXdb29v7rbHU+7w+3qq4vN1W59" +
                    "2rzdb9eb95vdfv5q9be//P3ri/urzTTz+83V6XC3sjfVxeZ43D88zvjD777569cXV+/uT4eb9X53u/33dvfPH07r6939cb95WL+7" +
                    "3Z3uV9XFcX84re9PD/vtfy8uq+nv5e3mZrv66veH/eFubdP0/jBtaPef7fX66SvXP9nRy8ur+ZXVb63yurHK+m6ad3O43q4/98KH" +
                    "eevjYb+7eli104zjDw/3u2lT6+P2dn377ubt9m7av8vL97u707ufzu6n2dOmt9vblVXzMvM3eNycTtu72/X9tK+r6k37afbp4bhd" +
                    "1fPubq43076+367L7A8cPy72Ec9qnCa/3+33H5Gs+nqa3t5ef5pspql/HXa3nyanTfx4cWlPoXkKzc8TmnXPp+ZPqdUptfpMqfnz" +
                    "qdVPqTUpteY8qTXPh9Y8hdam0NrzhDY8H1r7FFqXQuvOE9oXvKl1T6H1KbT+TN/U6udT659SG1Jqw0tSGxZq3f8VWvt8ZsNTZmPK" +
                    "bDzPf2lf8L/nCIe3VX58W53pL+gXHOCiFhAvMHF75AZmYLkamIvbIzdwA8vlwGpxe+QGdmC5Hlgjbo/cQBAsNwRrxe2RGziC5ZJg" +
                    "nbg9cgNNsNwTrBe3R24gCpabgg3i9sgNZMFyW7BR3B65gS947gsuXygf7YIveO4LbvpMvIDDUwnkXIKEoXADYfBcGFzCULiBMHgu" +
                    "DC5hKNxAGDwXBpcwFG4gDJ4Lg0sYCjcQBs+FwSUMhRsIg+fC4BKGwg2EwXNhcAlD4QbCUOfCUEsYylUNIAx1Lgy1TjAUbuALde4L" +
                    "tXyhcMOLj8jVR/KFwg18oc59oZYvFG7gC3XuC7V8oXADX6hzX6jlC4Ub+EKd+0ItXyjcwBfq3Bdq+ULhBr5Q575QyxcKN/CFJveF" +
                    "ptIH5eWKXhCGJheGRsJQuIEwNLkwNBKGwg2EocmFoZEwFG54vwK5YUHCULiBMDS5MDQShsINhKHJhaGRMBRuIAxNLgyNhKFwA2Fo" +
                    "cmFoJAyFGwhDkwtDI2Eo3EAY2lwYWp1gKDezgS+0uS+08oXCDXyhzX2hlS8UbuALbe4LrXyhcANfaHNfaOULhRve4kzucZYvFG7g" +
                    "C23uC618oXADX2hzX2jlC4Ub+EKb+0IrXyjcwBfa3Bda+ULhBr7Q5b7QyRfKcxzAF7rcFzr5QuEGvtDlvtDJFwo38IUu94VOvlC4" +
                    "gS90uS908oXCDXyhy32hky8UbvhUJPJYJPlC4Qa+0OW+0MkXCjfwhS73hU6+ULiBL3S5L3TyhcINfKHPfaGXL5QnmIEv9Lkv9PKF" +
                    "wg18oc99oZcvFG7gC33uC718oXADX+hzX+jlC4Ub+EKf+0IvXyjcwBf63Bd6+ULhhg9SJU9SlS8UbuALfe4LvXyhcANf6HNf6OUL" +
                    "hRv4wpD7wiBfKE/vBV8Ycl8Y5AuFG/jCkPvCIF8o3MAXhtwXBvlC4Qa+MOS+MMgXCjfwhSH3hUG+ULiBLwy5LwzyhcINfGHIfWGQ" +
                    "LxRumF4g7QX5QuEGvjDkvjDIFwo38IUx94VRvlDCFeALY+4Lo3yhcANfGHNfGOULhRv4wpj7wihfKNzAF8bcF0b5QuEGvjDmvjDK" +
                    "Fwo38IUx94VRvlC4gS+MuS+M8oXCDXxhzH1hlC8UbphrI702+ULh9pliG0u2yRiWZhtG2ypSbaskDQs67LZVJNxWyRsWdJhuq0i7" +
                    "rZI6LOiw3laRfFsle1jQYcCtIgW3SgKxoMOGW0UibpUcYkGHGbeKdNwqacSCDktuFUm5VTKJBR3G3CpSc6skEws6tAkWgFYBOpSM" +
                    "P5OAZg1o2cSCDm2CZaDVgQ7o0CZYCVop6IAObYLFoFWDDujQJlgPWkHogA5tgiWh1YQO6NAmWBVaWeiADm2ChaFVhg7o0CZYG1px" +
                    "6IAObYLkoU196AUdBqKNFKLNZRMLOrQJ0og2RaIDOrQJkok2daIDOrQJUoo2paIDOrQJEos21aIDOrQJ0os2BaMDOrQJkow2NaMD" +
                    "OrQJUo02ZaMDOrQJEo42laMDOrQJ0o42xaMXdFiPNpKPNvWjAzq0CVKQNiWkAzq0CRKRNlWkAzq0CdKRNoWkAzq0CZKSNrWkAzq0" +
                    "CVKTNuWkAzq0CRKUNhWlAzq0CdKUNkWlAzq0CZKVNnWlAzq0CVKWtkY2UdBhWtpIW9oUlw7o0CZIXtrUlw7o0CZIYdqUmA7o0CZI" +
                    "ZNpUmQ7o0CZIZ9oUmg7o0CZIatrUmg7o0CZIbdqUmw7o0CZIcNpUnA7o0CZIc9oUnQ7o0CZIdtrUnV7QYXjaSHnalJ4O6NAmSHza" +
                    "VJ8O6NAmSH/aFKAO6NAmSILa1KAO6NAmSIXalKEO6NAmSIjaVKIO6NAmSIvaFKMO6NAmSI7a1KMO6NAmSJHalKQO6NAmSJTaVKVe" +
                    "0GGW2kiX2hSmDujQJkia2tSmDujQJkid2pSnDujQJkig2lSoDujQJkij2s41Ut19CTq0CZKpNnWqAzq0CVKqNqWqAzq0CRKrNtWq" +
                    "Azq0CdKrNgWrAzq0CZKsNjWrF3QYrTZSrTZlqwM6tAkSrjaVqwM6tAnSrjbFqwM6tAmSrzb1qwM6tAlSsDYlrAM6tAkSsTZVrAM6" +
                    "tAnSsTaFrAM6tAmSsja1rAM6tAlSszblrAM6tAkStDYVrRd0mLQ20rQ2Ra0DOrQJkrU2da0DOrQJUrY2pa0DOrQJErc21a0DOrQJ" +
                    "0rc2Ba4DOrQJkrg2Na4DOrQJUrk2Za4DOrQJEro2la4DOrQJ0ro2xa4DOrQJkrs29a4XdBi8NlK8NiWvAzq0CRK9NlWvAzq0CdK9" +
                    "NoWvAzq0CZK+NrWvAzq0CVK/NuWvAzq0CRLANhWwAzq0CdLANkWwAzq0CZLBNnWwAzq0CVLCNqWwAzqwCSctbFcLu6BzbGE7aWG7" +
                    "WtgBnSE6J+hkEws6R3Q1QSebWNDViK4h6GQTC7oG0bUEnWxiQdciuo6gk00s6DpE1xN0sokFXY/oBoJONrGgGxDdSNDJJhZ0aBOk" +
                    "he1qYS/osIXtpIXtamEHdGgTpIXtamEHdGgTpIXtamEHdGgTpIXtamEHdGgTpIXtamEHdGgTpIXtamEHdGgTpIXtamEHdGgTpIXt" +
                    "amEHdGgTpIXtamEHdGgTpIXtamEv6LCF7aSF7WphB3RoE6SF7WphB3RoE6SF7WphB3RoE6SF7WphB3RoE6SF7WphB3RoE6SF7Wph" +
                    "B3RoE6SF7WphB3RoE6SF7WphB3RoE6SF7WphB3RoE6SF7WphL+iwhe2khe1qYQd0aBOkhe1qYQd0aBOkhe1qYQd0aBOkhe1qYQd0" +
                    "aBOkhe1qYQd0aBOkhe1qYQd0aBOkhe1qYQd0aBOkhe1qYQd0aBOkhe1qYQd0aBOkhe1qYS/osIXtpIXtamEHdGgTpIXtamEHdGgT" +
                    "pIXtamEHdGgTpIXtamEHdGgTpIXtamEHdGgTpIXtr6aF3b48OZQJksL2V5PCfgXk0CVICdtVwg7o0CVICdtVwg7o0CVICdtfTQm7" +
                    "f3FyGMJ2EsL2VxPC7l6eHJoE6WD7q+lgvwJyKBIkg+2vJoM9vDw59AhSwfZXU8F++eMSjGA7iWD72Uaw/dnsfry4end/Otysl9Ws" +
                    "T5u3++0EtJp2ZL5T3eaxr8qfy1999/NffPvLP/V//qb+x2/+WP16+gnMi0yHLPU0TnvbzMO08XYepzV08zgdDPbTOO3jMA/T7HEa" +
                    "p6Vs3tB8osjmLU17afPqZtez+iMLm1c4v1PYvMZuLlDN4/zKvMp+fuzjNA7zA1umcZxvtVzZm2q+SHoeu/n6hukLnz+ZnMZmPqqY" +
                    "xjmu7O3KPyzZTaPZRORn/wOpExki"
            },
            new EmbeddedPlotStyle
            {
                Name = "丢丢-A3",
                Description = "A3 版：红黄绿白0.13，其余0.09",
                Base64 =
                    "UElBRklMRVZFUlNJT05fMi4wLENUQlZFUjEsY29tcHJlc3MNCnBtemxpYmNvZGVj3vcwT5hXAQAgEgAAeNrl3UtvnclxBuCs+SsO" +
                    "vLfx1aVvCy6MxFlllcua4Ei0TYMiCYkaQwnmv6fr06jrgOV+g6wMuBaDQ5EEz6sast5+JJH98eHLh8+Pr2+PL8+3v7m5//B493b/" +
                    "09PD3f3P949P9tLtf/77f/3h5suH+/nKP95/eHv5fEu/O27uX1+fvv14xb/+/t/+4w83H75+eXv5dPf0+Pzw14fHP/357e7j45fX" +
                    "p/tvd1+fH9++3B7+4f/n5nLc/uafX55ePt/RzYV+vMw3F/7xstxc5MfLenPRHy+Xm0v58XK9udQfL7ebS/vxcr+59B8vj5vLWM91" +
                    "zCfzZ7anXs9N88lpPTvNp6f1/DQD0EpAMwKtDDRD0EpBMwatHDSD0EpCMwqtLDyz8MrCMwv7HGwQKwvPLLyy8MzCKwvPLLyy8MzC" +
                    "KwvPLLyy8MzCKwvPLLyyyMwiK4vMLLKyyMwi/n/F/resLDKzyMoiM4usLDKzyMoiM4usLDKzyMoiM4usLDqz6MqiM4uuLDqz6Mqi" +
                    "M4v654h9kqwsOrPoyqIzi64sOrPoyqIzi64sOrPoylJmlrKylJmlrCxlZikrS5lZyspSZpbin7H2KbuylJmlrCxlZikrS5lZyspS" +
                    "ZpaystSZpa4sdWapK0udWerKUmeWurLUmaWuLHVmqf71Y19AK0udWerKUmeWurLUmaWuLG1maStLm1naytJmlraytJmlrSxtZmkr" +
                    "S5tZ2srSZpbmX8325byytJmlrSxtZmkrS59Z+srSZ5a+svSZpa8sfWbpK0ufWfrK0meWvrL0maWvLH1m6b5bbLmsLH1m6SvLmFnG" +
                    "yjJmlrGyjJllrCxjZhkry5hZxsoyZpaxsoyZZawsY2YZK8uYWYZvOlt1V7vuXHa+7Q5bd4fvu8MW3uEb77CVd/jOO2zpHb71Dlt7" +
                    "h++9wxbf4ZvvsNV3+O47bPkdvv0OW3+H5zuX8fU2Ptex5zsX8tVGPlfy1U4+l/LVVj7X8tVePhfz1WY+V/PVbj6X89V2Ptez72ey" +
                    "BU2+oclWNPFVX5yF4flsTZPvabJFTb6pyVY1+a4mW9bk25psXZPva7KFTb6xyVY2+c4mW9rkW5tsbZPvbbLFTXLVaGeleT5b3uTb" +
                    "m2x9k+9vsgVOvsHJVjj5Didb4uRbnGyNk+9xskVOvsnJVjn5Lidb5uTbnGydk1517lm6ns9WOvlOJ1vq5FudbK2T73WyxU6+2clW" +
                    "O/luJ1vu5NudbL2T73eyBU++4clWPPmOJ1vyVK5OBeexwPPZoiff9GSrnnzXky178m1Ptu7J9z3Zwiff+GQrn3znky198q1PtvbJ" +
                    "9z7Z4iff/GSrn+rVueU8uHg+W//k+5+sAMgbgKwCyDuArATIW4CsBsh7gKwIyJuArArIu4CsDMjbgKwOyPuArBCoXZ2szqOV57NS" +
                    "IG8Fslog7wWyYiBvBrJqIO8GsnIgbweyeiDvB7KCIG8Isoog7wiykiBvCbKaoH519jsPf57PqoK8K8jKgrwtyOqCvC/ICoO8Mcgq" +
                    "g7wzyEqDvDXIaoO8N8iKg7w5yKqDvDvIyoPG1en0PJ5enU/PA6qfUK0/2PuDrT/Y+4OtP9j7g60/2PuDrT/Y+4OtP9j7g60/2PuD" +
                    "rT/Y+4OtP9j7g60/mK5O0OcR2vNZf7D3B1t/sPcHW3+w9wdbf7D3B1t/sPcHW3+w9wdbf7D3B1t/8NX5/jzgX53wzyP+9Rn/POR7" +
                    "vvOYf3XOPw/6Vyf986h/ddY/D/tXp/3zuH913j8P/Fcn/vPI7/3B1h/s/cHWH+z9wdYfLFcKORni+aw/2PuDrT/Y+4OtP9j7g60/" +
                    "2PuDrT/Y+4OtP9j7g60/2PuDrT/Y+4OtP9j7g60/WK+cdELJ81l/sPcHW3+w9wdbf7D3B1t/sPcHW3+w9wdbf7D3B1t/sPcHW3+w" +
                    "9wdbf7D3B1t/cLmSXLn55eb16eXt7svbt+9Gnv9dnu8/PVxZ+fL0Mi3++N8PH+/ev+XjteX/xX9xvvGDvdvtb+eBT3SeAm25Xj69" +
                    "fHy4+1tvOF939/ry9Pjh2+0c2+X1z9++PM7nvXt9eL57/vrpp4fP0/OXy8+Pn9++xlfPp354eL49j6AX+wOB1/u3t4fPz3dfZvDb" +
                    "43fl11e/fXt9uLXPu8v9x/uZ9eeHu/Xq888dvr/b9z9OuJ3zu/zx8enp+3xurU8uD88ff/3lnOblLy+Pz7/+cj7FL3OfvZ8gbyfI" +
                    "aIKcdoL8foKynaCgCUraCcr7Cep2goomqP8YE+T//wT1/QTLdoIFTbCknWB5P8G6nWBFE6xpJ1jfT7BtJ9jQBFvaPdjeT7BvJ9jR" +
                    "BPvfaYL17/0p2N8PcGwHONAAR9ov4hEO1Mf+RH3AI/WRdogUWQJcgmFCeacYaEJ7mxDECXHeKQae0N4nBIFCkneKgSi0NwpBpFBe" +
                    "pVBgCu2dQhAqlFcqFKhCe6sQxArl1QoFrtDeKwTBQi3vFANZaG8WgmihnneKwS20hwtBuVBeulCwC+/twtAunNcuHOzCe7swtAvn" +
                    "tQvHv1YBf6+C/2Ilr1042IX3dmFoF85rFw524b1dGNqF89qFg114bxeGduG8duFgF97bhaFdOK9dONiF93ZhaBfOaxcOduG9XRja" +
                    "hfPahYNdeG8XhnbhvHbhYBfZ20WgXSSvXSTYRfZ2EWgXyWsXCXaRvV0E2kXy2kXiPwsD/y4M/8OwvHaRYBfZ20WgXSSvXSTYRfZ2" +
                    "EWgXyWsXCXaRvV0E2kXy2kWCXWRvF4F2kbx2kWAX2dtFoF0kr10k2EX2dhFoF8lrFwl20b1dFNpF89pFg110bxeFdtG8dtFgF93b" +
                    "RaFdNK9dNNhF93ZRaBfNaxeN39YCvq8Ff2NL4u9sCXbRvV0U2kXz2kWDXXRvF4V20bx20WAX3dtFoV00r1002EX3dlFoF81rFw12" +
                    "0b1dFNpF89pFg13K3i4F2qXktUsJdil7uxRol5LXLiXYpeztUqBdSl67lGCXsrdLgXYpee1Sgl3K3i4F2qXktUuJ35YPvi8ff2N+" +
                    "4u/MD3Ype7sUaJeS1y4l2KXs7VKgXUpeu5Rgl7K3S4F2KXntUoJdyt4uBdql5LVLCXape7tUaJea1y412KXu7VKhXWpeu9Rgl7q3" +
                    "S4V2qXntUoNd6t4uFdql5rVLDXape7tUaJea1y412KXu7VKhXWpeu9T4Y8XAzxXDP1gs8U8WC3ape7tUaJea1y412KXu7VKhXWpe" +
                    "u9Rgl7q3S4V2qXntUoNd2t4uDdql5bVLC3Zpe7s0aJeW1y4t2KXt7dKgXVpeu7Rgl7a3S4N2aXnt0oJd2t4uDdql5bVLC3Zpe7s0" +
                    "aJeW1y4t2KXt7dKgXVpeu7T4Y5HBz0XGPxg5r11asEvb26VBu7S8dmnBLm1vlwbt0vLapQW79L1dOrRLz2uXHuzS93bp0C49r116" +
                    "sEvf26VDu/S8dunBLn1vlw7t0vPapQe79L1dOrRLz2uXHuzS93bp0C49r116sEvf26VDu/S8dunBLn1vlw7t0vPapcdrXcC9Lvhi" +
                    "l7x26cEufW+XDu3S89qlB7uMvV0GtMvIa5cR7DL2dhnQLiOvXUawy9jbZUC7jLx2GcEuY2+XAe0y8tplBLuMvV0GtMvIa5cR7DL2" +
                    "dhnQLiOvXUawy9jbZUC7jLx2GcEuY2+XAe0y8tplBLuMvV0GtMvIa5cR76UEF1PimykTX035N+6mRJdT/h+3U2a+njLeT3mACyoP" +
                    "fEPlkfiKyiPeUXmASyoPfEvlkfiayiPeU3mAiyoPfFPlkfiqyiPeVXmAyyoPfFvlkfi6yiPeV3mACysPfGPlkfjKyiPeWXmASysP" +
                    "fGvlkfjayiPeW3mAiysPfHPlkfjqyiPeXXmAyysPfHvlkfj6yiPeX3mACywPfIPlkfgKyyMah4BxCBuHEhuHonEIGIewcSixcSga" +
                    "h4BxCBuHEhuHonEIGIewcSixcSgah4BxCBuHEhuHonEIGIewcSixcSgah4BxCBuHEhuHonEIGIewcSixcSgah4BxCBuHEhuHonEI" +
                    "GIewcSixcSgah4FxGBuHExuHo3EYGIexcTixcTgah4FxGBuHExuHo3EYGIexcTixcTgah4FxGBuHExuHo3EYGIexcTixcTgah4Fx" +
                    "GBuHExuHo3EYGIexcTixcTgah4FxGBuHExuHo3EYGIexcTixcTgaR4BxBBtHEhtHonEEGEewcSSxcSQaR4BxBBtHEhtHonEEGEew" +
                    "cSSxcSQaR4BxBBtHEhtHonEEGEewcSSxcSQaR4BxBBtHEhtHonEEGEewcSSxcSQaR4BxBBtHEhtHonEEGEewcSSxcSQaR4FxFBtH" +
                    "ExtHo3EUGEexcTSxcTQaR4FxFBtHExtHo3EUGEexcTSxcTQaR4FxFBtHExtHo3EUGEexcTSxcTQaR4FxFBtHExtHo3EUGEexcTSx" +
                    "cTQaR4FxFBtHExtHo3EUGEexcTSxcTQapwDjFGycktg4JRqnAOMUbJyS2DglGqcA4xRsnJLYOCUapwDjFGycktg4JRqnAOMUbJyS" +
                    "2DglGqcA4xRsnJLYOCUapwDjFGycktg4JRqnAOMUbJyS2DglGqcA4xRsnJLYOCUapwDjFGycktg4JRqnAuNUbJya2Dg1GqcC41Rs" +
                    "nJrYODUapwLjVGycmtg4NRqnAuNUbJya2Dg1GqcC41RsnJrYODUapwLjVGycmtg4NRqnAuNUbJya2Dg1GqcC41RsnJrYODUapwLj" +
                    "VGycmtg4NRqnAuNUbJya2Dg1GqcB4zRsnJbYOC0apwHjNGycltg4LRqnAeM0bJyW2DgtGqcB4zRsnJbYOC0apwHjNGycltg4LRqn" +
                    "AeM0bJyW2DgtGqcB4zRsnJbYOC0apwHjNGycltg4LRqnAeM0bJyW2DgtGqcB4zRsnJbYOC0apwPjdGycntg4PRqnA+N0bJye2Dg9" +
                    "GqcD43RsnJ7YOD0apwPjdGycntg4PRqnA+N0bJye2Dg9GqcD43RsnJ7YOD0apwPjdGycntg4PRqnA+N0bJye2Dg9GqcD43RsnJ7Y" +
                    "OD0apwPjdGycntg4PRpnAOMMbJyR2DgjGmcA4wxsnJHYOCMaZwDjDGyckdg4IxpnAOMMbJyR2DgjGmcA4wxsnJHYOCMaZwDjDGyc" +
                    "kdg4IxpnAOMMbJyR2DgjGmcA4wxsnJHYOCMaZwDjDGyckdg4IxpnAOMMbJyR2DgjGIePvXG+v207ye9vzjnJ+XuPkyQwScKTpMST" +
                    "pDhJBpNkPElOPEmOkxQwScGTlMSTlDhJBZNUPElNPEmNkyxgkgVPsiSeZImTrGCSFU+yJp5kjZNsYJINT7IlnmSLk+xgkh1Psiee" +
                    "ZI+THGCSA09yJJ5kNA4B4xA2DiU2DkXjEDAOYeNQYuNQNA4B4xA2DiU2DkXjEDAOYeNQYuNQNA4B4xA2DiU2DkXjEDAOYeNQYuNQ" +
                    "NA4B4xA2DiU2DkXjEDAOYeNQYuNQNA4B4xA2DiU2DkXjEDAOYeNQYuNQNA4D4zA2Dic2DkfjMDAOY+NwYuNwNA4D4zA2Dic2Dkfj" +
                    "MDAOY+NwYuNwNA4D4zA2Dic2DkfjMDAOY+NwYuNwNA4D4zA2Dic2DkfjMDAOY+NwYuNwNA4D4zA2Dic2DkfjMDAOY+NwYuNwNI4A" +
                    "4wg2jiQ2jkTjCDCOYONIYuNINI4A4wg2jiQ2jkTjCDCOYONIYuNINI4A4wg2jiQ2jkTjCDCOYONIYuNINI4A4wg2jiQ2jkTjCDCO" +
                    "YONIYuNINI4A4wg2jiQ2jkTjCDCOYONIYuNINI4C4yg2jiY2jkbjKDCOYuNoYuNoNI4C4yg2jiY2jkbjKDCOYuNoYuNoNI4C4yg2" +
                    "jiY2jkbjKDCOYuNoYuNoNI4C4yg2jiY2jkbjKDCOYuNoYuNoNI4C4yg2jiY2jkbjKDCOYuNoYuNoNE4BxinYOCWxcUo0TgHGKdg4" +
                    "JbFxSjROAcYp2DglsXFKNE4BxinYOCWxcUo0TgHGKdg4JbFxSjROAcYp2DglrXF+ufnw9cvby6c7/yh3b/c/PT3M8R4zx4xH9jDf" +
                    "me1xHnJkPs5Aag/zCYo9zjdXe5ynyTYfZ45uD/PVYz7O9yL7YPbXZWQfbiYh+3BmS5Lvv12yD2jLgewjVrt1zx7tLfYhm/341vnY" +
                    "7Ucczcdh3wZ8SxaQyR6r/XuS+QLbn7nOR7VzyXy0W+653PL5nnU+Es3f9T/9LzG9YXU="
            },
            new EmbeddedPlotStyle
            {
                Name = "丢丢-A3加强",
                Description = "A3 加强版：红0.15/绿0.18，其余同 A3",
                Base64 =
                    "UElBRklMRVZFUlNJT05fMi4wLENUQlZFUjEsY29tcHJlc3MNCnBtemxpYmNvZGVj8EvKsJhXAQAoEgAAeNrl3UtvXElyBWCv+SsK" +
                    "s/fgxiNfCy4Me7zyyo81wZY4HhoUSUhUG7LR/90ZV62MAmPyGL0aoGPRKIokWEfRZJz8JJH58eHLh8+Pr2+PL8+3f7i5//B493b/" +
                    "09PD3f3P949P9tLtv//rf/zp5suH+/nKP99/eHv5fEt/PG7uX1+fvv14xT//w7/8259uPnz98vby6e7p8fnhvx8e//Mvb3cfH7+8" +
                    "Pt1/u/v6/Pj25fbwD/+/N5fj9g//+PL08vmObi7042W+ufCPl+XmIj9e1puL/ni53FzKj5frzaX+eLndXNqPl/vNpf94edxcxnqu" +
                    "Yz6ZP7M99Xpumk9O69lpPj2t56cZgFYCmhFoZaAZglYKmjFo5aAZhFYSmlFoZeGZhVcWnlnY52CDWFl4ZuGVhWcWXll4ZuGVhWcW" +
                    "Xll4ZuGVhWcWXll4ZuGVRWYWWVlkZpGVRWYW8f8r9r9lZZGZRVYWmVlkZZGZRVYWmVlkZZGZRVYWmVlkZdGZRVcWnVl0ZdGZRVcW" +
                    "nVnUP0fsk2Rl0ZlFVxadWXRl0ZlFVxadWXRl0ZlFV5Yys5SVpcwsZWUpM0tZWcrMUlaWMrMU/4y1T9mVpcwsZWUpM0tZWcrMUlaW" +
                    "MrOUlaXOLHVlqTNLXVnqzFJXljqz1JWlzix1ZakzS/WvH/sCWlnqzFJXljqz1JWlzix1ZWkzS1tZ2szSVpY2s7SVpc0sbWVpM0tb" +
                    "WdrM0laWNrM0/2q2L+eVpc0sbWVpM0tbWfrM0leWPrP0laXPLH1l6TNLX1n6zNJXlj6z9JWlzyx9ZekzS/fdYstlZekzS19Zxswy" +
                    "VpYxs4yVZcwsY2UZM8tYWcbMMlaWMbOMlWXMLGNlGTPLWFnGzDJ809mqu9p157LzbXfYujt83x228A7feIetvMN33mFL7/Ctd9ja" +
                    "O3zvHbb4Dt98h62+w3ffYcvv8O132Po7PN+5jK+38bmOPd+5kK828rmSr3byuZSvtvK5lq/28rmYrzbzuZqvdvO5nK+287mefT+T" +
                    "LWjyDU22oomv+uIsDM9na5p8T5MtavJNTbaqyXc12bIm39Zk65p8X5MtbPKNTbayyXc22dIm39pka5t8b5MtbpKrRjsrzfPZ8ibf" +
                    "3mTrm3x/ky1w8g1OtsLJdzjZEiff4mRrnHyPky1y8k1OtsrJdznZMiff5mTrnPSqc8/S9Xy20sl3OtlSJ9/qZGudfK+TLXbyzU62" +
                    "2sl3O9lyJ9/uZOudfL+TLXjyDU+24sl3PNmSp3J1KjiPBZ7PFj35pidb9eS7nmzZk297snVPvu/JFj75xidb+eQ7n2zpk299srVP" +
                    "vvfJFj/55idb/VSvzi3nwcXz2fon3/9kBUDeAGQVQN4BZCVA3gJkNUDeA2RFQN4EZFVA3gVkZUDeBmR1QN4HZIVA7epkdR6tPJ+V" +
                    "AnkrkNUCeS+QFQN5M5BVA3k3kJUDeTuQ1QN5P5AVBHlDkFUEeUeQlQR5S5DVBPWrs995+PN8VhXkXUFWFuRtQVYX5H1BVhjkjUFW" +
                    "GeSdQVYa5K1BVhvkvUFWHOTNQVYd5N1BVh40rk6n5/H06nx6HlD9hGr9wd4fbP3B3h9s/cHeH2z9wd4fbP3B3h9s/cHeH2z9wd4f" +
                    "bP3B3h9s/cHeH2z9wXR1gj6P0J7P+oO9P9j6g70/2PqDvT/Y+oO9P9j6g70/2PqDvT/Y+oO9P9j6g6/O9+cB/+qEfx7xr8/45yHf" +
                    "853H/Ktz/nnQvzrpn0f9q7P+edi/Ou2fx/2r8/554L868Z9Hfu8Ptv5g7w+2/mDvD7b+YLlSyMkQz2f9wd4fbP3B3h9s/cHeH2z9" +
                    "wd4fbP3B3h9s/cHeH2z9wd4fbP3B3h9s/cHeH2z9wXrlpBNKns/6g70/2PqDvT/Y+oO9P9j6g70/2PqDvT/Y+oO9P9j6g70/2PqD" +
                    "vT/Y+oO9P9j6g8uV5MrNLzevTy9vd1/evn038vzv8nz/6eHKypenl2nxx/95+Hj3/i0fry3/T/6L840f7N1u/34e+ETnKdCW6+XT" +
                    "y8eHu7/2hvN1d68vT48fvt3OsV1e//Lty+N83rvXh+e756+ffnr4PD1/ufz8+Pnta3z1fOqHh+fb8wh6sT8QeL1/e3v4/Hz3ZQa/" +
                    "Pf5Yfn3127fXh1v7vLvcf7yfWX9+uFuvPv/c4fu7ff/jhNs5r8ufH5+evs/n1vrk8vD88ddf2lv/6+Xx+ddfzqf4Ze6z9xPk7QQZ" +
                    "TZB/HxOU3z5Bfj9B2U5Q0ATl9zHB8tsnKO8nqNsJKpqg/j4myL99gvp+gmU7wYImWNJOsLyfYN1OsKIJ1rQTrO8n2LYTbGiCLW2T" +
                    "tPcT7NsJdjTB/jeaYP1bfwr29wMc2wEONMCR9ot4hAP1sT9RH/BIfaQdIkWWAJdgmFDeKQaa0N4mBHFCnHeKgSe09wlBoJDknWIg" +
                    "Cu2NQhAplFcpFJhCe6cQhArllQoFqtDeKgSxQnm1QoErtPcKQbBQyzvFQBbam4UgWqjnnWJwC+3hQlAulJcuFOzCe7swtAvntQsH" +
                    "u/DeLgztwnntwvGvVcDfq+C/WMlrFw524b1dGNqF89qFg114bxeGduG8duFgF97bhaFdOK9dONiF93ZhaBfOaxcOduG9XRjahfPa" +
                    "hYNdeG8XhnbhvHbhYBfe24WhXTivXTjYRfZ2EWgXyWsXCXaRvV0E2kXy2kWCXWRvF4F2kbx2kfjPwsC/C8P/MCyvXSTYRfZ2EWgX" +
                    "yWsXCXaRvV0E2kXy2kWCXWRvF4F2kbx2kWAX2dtFoF0kr10k2EX2dhFoF8lrFwl2kb1dBNpF8tpFgl10bxeFdtG8dtFgF93bRaFd" +
                    "NK9dNNhF93ZRaBfNaxcNdtG9XRTaRfPaReO3tYDva8Hf2JL4O1uCXXRvF4V20bx20WAX3dtFoV00r1002EX3dlFoF81rFw120b1d" +
                    "FNpF89pFg110bxeFdtG8dtFgl7K3S4F2KXntUoJdyt4uBdql5LVLCXYpe7sUaJeS1y4l2KXs7VKgXUpeu5Rgl7K3S4F2KXntUuK3" +
                    "5YPvy8ffmJ/4O/ODXcreLgXapeS1Swl2KXu7FGiXktcuJdil7O1SoF1KXruUYJeyt0uBdil57VKCXereLhXapea1Sw12qXu7VGiX" +
                    "mtcuNdil7u1SoV1qXrvUYJe6t0uFdql57VKDXereLhXapea1Sw12qXu7VGiXmtcuNf5YMfBzxfAPFkv8k8WCXereLhXapea1Sw12" +
                    "qXu7VGiXmtcuNdil7u1SoV1qXrvUYJe2t0uDdml57dKCXdreLg3apeW1Swt2aXu7NGiXltcuLdil7e3SoF1aXru0YJe2t0uDdml5" +
                    "7dKCXdreLg3apeW1Swt2aXu7NGiXltcuLf5YZPBzkfEPRs5rlxbs0vZ2adAuLa9dWrBL29ulQbu0vHZpwS59b5cO7dLz2qUHu/S9" +
                    "XTq0S89rlx7s0vd26dAuPa9derBL39ulQ7v0vHbpwS59b5cO7dLz2qUHu/S9XTq0S89rlx7s0vd26dAuPa9derBL39ulQ7v0vHbp" +
                    "8VoXcK8Lvtglr116sEvf26VDu/S8dunBLmNvlwHtMvLaZQS7jL1dBrTLyGuXEewy9nYZ0C4jr11GsMvY22VAu4y8dhnBLmNvlwHt" +
                    "MvLaZQS7jL1dBrTLyGuXEewy9nYZ0C4jr11GsMvY22VAu4y8dhnBLmNvlwHtMvLaZcR7KcHFlPhmysRXU/6VuynR5ZT/z+2Uma+n" +
                    "jPdTHuCCygPfUHkkvqLyiHdUHuCSygPfUnkkvqbyiPdUHuCiygPfVHkkvqryiHdVHuCyygPfVnkkvq7yiPdVHuDCygPfWHkkvrLy" +
                    "iHdWHuDSygPfWnkkvrbyiPdWHuDiygPfXHkkvrryiHdXHuDyygPfXnkkvr7yiPdXHuACywPfYHkkvsLyiMYhYBzCxqHExqFoHALG" +
                    "IWwcSmwcisYhYBzCxqHExqFoHALGIWwcSmwcisYhYBzCxqHExqFoHALGIWwcSmwcisYhYBzCxqHExqFoHALGIWwcSmwcisYhYBzC" +
                    "xqHExqFoHALGIWwcSmwcisZhYBzGxuHExuFoHAbGYWwcTmwcjsZhYBzGxuHExuFoHAbGYWwcTmwcjsZhYBzGxuHExuFoHAbGYWwc" +
                    "TmwcjsZhYBzGxuHExuFoHAbGYWwcTmwcjsZhYBzGxuHExuFoHAbGYWwcTmwcjsYRYBzBxpHExpFoHAHGEWwcSWwcicYRYBzBxpHE" +
                    "xpFoHAHGEWwcSWwcicYRYBzBxpHExpFoHAHGEWwcSWwcicYRYBzBxpHExpFoHAHGEWwcSWwcicYRYBzBxpHExpFoHAHGEWwcSWwc" +
                    "icZRYBzFxtHExtFoHAXGUWwcTWwcjcZRYBzFxtHExtFoHAXGUWwcTWwcjcZRYBzFxtHExtFoHAXGUWwcTWwcjcZRYBzFxtHExtFo" +
                    "HAXGUWwcTWwcjcZRYBzFxtHExtFoHAXGUWwcTWwcjcYpwDgFG6ckNk6JxinAOAUbpyQ2TonGKcA4BRunJDZOicYpwDgFG6ckNk6J" +
                    "xinAOAUbpyQ2TonGKcA4BRunJDZOicYpwDgFG6ckNk6JxinAOAUbpyQ2TonGKcA4BRunJDZOicYpwDgFG6ckNk6JxqnAOBUbpyY2" +
                    "To3GqcA4FRunJjZOjcapwDgVG6cmNk6NxqnAOBUbpyY2To3GqcA4FRunJjZOjcapwDgVG6cmNk6NxqnAOBUbpyY2To3GqcA4FRun" +
                    "JjZOjcapwDgVG6cmNk6NxqnAOBUbpyY2To3GacA4DRunJTZOi8ZpwDgNG6clNk6LxmnAOA0bpyU2TovGacA4DRunJTZOi8ZpwDgN" +
                    "G6clNk6LxmnAOA0bpyU2TovGacA4DRunJTZOi8ZpwDgNG6clNk6LxmnAOA0bpyU2TovGacA4DRunJTZOi8bpwDgdG6cnNk6PxunA" +
                    "OB0bpyc2To/G6cA4HRunJzZOj8bpwDgdG6cnNk6PxunAOB0bpyc2To/G6cA4HRunJzZOj8bpwDgdG6cnNk6PxunAOB0bpyc2To/G" +
                    "6cA4HRunJzZOj8bpwDgdG6cnNk6PxhnAOAMbZyQ2zojGGcA4AxtnJDbOiMYZwDgDG2ckNs6IxhnAOAMbZyQ2zojGGcA4AxtnJDbO" +
                    "iMYZwDgDG2ckNs6IxhnAOAMbZyQ2zojGGcA4AxtnJDbOiMYZwDgDG2ckNs6IxhnAOAMbZyQ2zgjG4WNvnO9v207y+5tzTnL+3uMk" +
                    "CUyS8CQp8SQpTpLBJBlPkhNPkuMkBUxS8CQl8SQlTlLBJBVPUhNPUuMkC5hkwZMsiSdZ4iQrmGTFk6yJJ1njJBuYZMOTbIkn2eIk" +
                    "O5hkx5PsiSfZ4yQHmOTAkxyJJxmNQ8A4hI1DiY1D0TgEjEPYOJTYOBSNQ8A4hI1DiY1D0TgEjEPYOJTYOBSNQ8A4hI1DiY1D0TgE" +
                    "jEPYOJTYOBSNQ8A4hI1DiY1D0TgEjEPYOJTYOBSNQ8A4hI1DiY1D0TgEjEPYOJTYOBSNw8A4jI3DiY3D0TgMjMPYOJzYOByNw8A4" +
                    "jI3DiY3D0TgMjMPYOJzYOByNw8A4jI3DiY3D0TgMjMPYOJzYOByNw8A4jI3DiY3D0TgMjMPYOJzYOByNw8A4jI3DiY3D0TgMjMPY" +
                    "OJzYOByNI8A4go0jiY0j0TgCjCPYOJLYOBKNI8A4go0jiY0j0TgCjCPYOJLYOBKNI8A4go0jiY0j0TgCjCPYOJLYOBKNI8A4go0j" +
                    "iY0j0TgCjCPYOJLYOBKNI8A4go0jiY0j0TgCjCPYOJLYOBKNo8A4io2jiY2j0TgKjKPYOJrYOBqNo8A4io2jiY2j0TgKjKPYOJrY" +
                    "OBqNo8A4io2jiY2j0TgKjKPYOJrYOBqNo8A4io2jiY2j0TgKjKPYOJrYOBqNo8A4io2jiY2j0TgKjKPYOJrYOBqNU4BxCjZOSWyc" +
                    "Eo1TgHEKNk5JbJwSjVOAcQo2TklsnBKNU4BxCjZOSWycEo1TgHEKNk5JbJwSjVOAcQo2TklrnF9uPnz98vby6c4/yt3b/U9PD3O8" +
                    "x8wx45E9zHdme5yHHJmPM5Daw3yCYo/zzdUe52myzceZo9vDfPWYj/O9yD6Y/XUZ2YebScg+nNmS5Ptvl+wD2nIg+4jVbt2zR3uL" +
                    "fchmP751Pnb7EUfzcdi3Ad+SBWSyx2r/nmS+wPZnrvNR7VwyH+2Wey63fL5nnY9E83f9d/8HAbVheA=="
            },
            new EmbeddedPlotStyle
            {
                Name = "丢丢-极简",
                Description = "极简版：仅红0.18/黄0.35，其余0.09",
                Base64 =
                    "UElBRklMRVZFUlNJT05fMi4wLENUQlZFUjEsY29tcHJlc3MNCnBtemxpYmNvZGVjDFoy8BRJAQB1EAAAeNrtnctuXNcRRTPur2h4" +
                    "HuPuuu8BB0HgjDLKY0zQVDtmQJGESDlQAv97Tl2RVWWWTwGeGnsg3FaT6N7aIqvO4qPXh8vz7ae7p5e7x4erb043t3fXLzff31+u" +
                    "b366ubvXW1f/+Ns/vzs93960O3+4uX15/HSFb4fTzdPT/Ze3O/7yp7/+/bvT7efnl8eP1/d3D5f/XO7+9ePL9Ye756f7my/Xnx/u" +
                    "Xp6vBn/4/53Ow9U3f368f/x0jdMZb7fldJa32+PpPL7dnk7n6e32fDrPb7eX03l5u72ezuvb7e103t5u76fzbs81tCfzZ9antudG" +
                    "e3LYs6M9Pez50QLAEqBFgGVACwFLgRYDlgMtCCwJWhRYFmlZxLJIyyLegxZhWaRlEcsiLYtYFmlZxLJIyyKWRVoWsSzSsohlkZZF" +
                    "LMvYsoyWZWxZRssytiyj/6/of4tlGVuW0bKMLctoWcaWZbQsY8syWpaxZRkty9iyjJZlalkmyzK1LJNlmVqWybJMLcvkHyP6QWJZ" +
                    "ppZlsixTyzJZlqllmSzL1LJMlmVqWSbLMrcss2WZW5bZsswty2xZ5pZltixzyzL7R6x+yFqWuWWZLcvcssyWZW5ZZssytyyzZVla" +
                    "lsWyLC3LYlmWlmWxLEvLsliWpWVZLMvSsiz++aOfQJZlaVkWy7K0LItlWVqWxbKsLctqWdaWZbUsa8uyWpa1ZVkty9qyrJZlbVlW" +
                    "y7K2LKt/Nuuns2VZW5bVsqwty2pZtpZlsyxby7JZlq1l2SzL1rJslmVrWTbLsrUsm2XZWpbNsmwty+azRYeLZdlals2y7C3Lbln2" +
                    "lmW3LHvLsluWvWXZLcvesuyWZW9Zdsuytyy7Zdlblt2y7C3L7pNOR12Ydcew82k36LgbfN4NOvAGn3iDjrzBZ96gQ2/wqTfo2Bt8" +
                    "7g06+AaffIOOvsFn36DDb/DpN+j4GzzfMYzjND7Gsec7BnKYyMdIDjP5GMphKh9jOczlYzCHyXyM5jCbj+EcpvMxnn0+Qwc0fEJD" +
                    "RzQk7ItjYXg+HdPwOQ0d1PBJDR3V8FkNHdbwaQ0d1/B5DR3Y8IkNHdnwmQ0d2vCpDR3b8LkNHdwYw0Y7Vprn0+ENn97Q8Q2f39AB" +
                    "Dp/g0BEOn+HQIQ6f4tAxDp/j0EEOn+TQUQ6f5dBhDp/m0HGOKezcY+l6Ph3p8JkOHerwqQ4d6/C5Dh3s8MkOHe3w2Q4d7vDpDh3v" +
                    "8PkOHfDwCQ8d8fAZDx3ymMOp4DgWeD4d9PBJDx318FkPHfbwaQ8d9/B5Dx348IkPHfnwmQ8d+vCpDx378LkPHfzwyQ8d/VjCueU4" +
                    "uHg+Hf/w+Q9dAPANAF0B8B0AXQLwLQBdA/A9AF0E8E0AXQXwXQBdBvBtAF0H8H0AXQhYw8nqOFp5Pl0K8K0AXQvwvQBdDPDNAF0N" +
                    "8N0AXQ7w7QBdD/D9AF0Q8A0BXRHwHQFdEvAtAV0T2MLZ7zj8eT5dFfBdAV0W8G0BXRfwfQFdGPCNAV0Z8J0BXRrwrQFdG/C9AV0c" +
                    "8M0BXR3w3QFdHtjD6fQ4nobz6XFA9ROq7g/x/SG6P8T3h+j+EN8fovtDfH+I7g/x/SG6P8T3h+j+EN8fovtDfH+I7g/x/SG6PwTh" +
                    "BH0coT2f7g/x/SG6P8T3h+j+EN8fovtDfH+I7g/x/SG6P8T3h+j+EN8fovtDwvn+OOCHE/5xxI9n/OOQ7/mOY3445x8H/XDSP476" +
                    "4ax/HPbDaf847ofz/nHgDyf+48jv+0N0f4jvD9H9Ib4/RPeHjIFCDgzxfLo/xPeH6P4Q3x+i+0N8f4juD/H9Ibo/xPeH6P4Q3x+i" +
                    "+0N8f4juD/H9Ibo/xPeH6P6QKXDSAUqeT/eH+P4Q3R/i+0N0f4jvD9H9Ib4/RPeH+P4Q3R/i+0N0f4jvD9H9Ib4/RPeH+P4Q3R8y" +
                    "B5KbTz+fnu4fX66fX758ZeT25/xw8/ESWPl8/9hY/O6/lw/X79/y4Rcsfz7f6luu/tjOeOPUDn46T88fHz9crn/tDcd910+P93e3" +
                    "X65aU+enH78837Wnun66PFw/fP74/eXTVWvo/NPdp5fPv7y7FXFuT325PFwdp86zfg3g6ebl5fLp4fq5Zb0avp1f73758nS50g+1" +
                    "882Hm5b1p8u13X18qeHru339CsIR5Ie7+/uvlVzpCjlfHj68/rUVeP73493D61/bO//cRtj70qRbmvw+S9t/e2nyvrSxW9r4+yxN" +
                    "fntp4/vSpm5pE0t7LW16X9rcLW1maa+lze9LW7qlLSzttbTlfWlrt7SVpb2Wtr4vbeuWtrG019K296Xt3dJ2lvZa2p4Ot0P/dDuw" +
                    "trfjbYaCggrA3t56S1yAPhhA2NtbbwkN0GcDEA6st0QH6OMByAfWWwIE9AkBRATrLTEC+pAAUoL1ljABfU4AQcF6S6SAPiqArGC9" +
                    "JVhAnxZAXLDeEi9InxeEvGBf2U28IH1eEPKC9Za/j1B8I4G8YL0lXpA+Lwh5wXpLvCB9XhDygvWWeEH6vCDkBest8YL0eUHIC9Zb" +
                    "4gXp84KQF6y3xAvS5wUhL1hviRekzwtCXrDeEi+MfV4YyQv2Qw2JF8Y+L4zkBest8cLY54WRvGC95R89Kn72iLxgvSVeGPu8MJIX" +
                    "rLfEC2OfF0bygvWWeGHs88JIXrDeEi+MfV4YyQvWW+KFsc8LI3nBeku8MPZ5YSQvWG+JF6Y+L0zkBft53sQLU58XJvKC9ZZ4Yerz" +
                    "wkResN4SL0x9XpjIC9Zb/m2F4tcVyAvWW+KFqc8LE3nBeku8MPV5YSIvWG+JF6Y+L0zkBest8cLU54WJvGC9JV6Y+rwwkRest8QL" +
                    "c58XZvKC/Spb4oW5zwszecF6S7ww93lhJi9Yb4kX5j4vzOQF6y3xwtznhZm8YL3lX3AufsOZvGC9JV6Y+7wwkxest8QLc58XZvKC" +
                    "9ZZ4Ye7zwkxesN4SL8x9XpjJC9Zb4oWlzwsLecFexSHxwtLnhYW8YL0lXlj6vLCQF6y3xAtLnxcW8oL1lnhh6fPCQl6w3hIvLH1e" +
                    "WMgL1lt+TaTiRZHIC9Zb4oWlzwsLecF6S7yw9HlhIS9Yb4kXlj4vLOQF6y3xwtrnhZW8YC9glnhh7fPCSl6w3hIvrH1eWMkL1lvi" +
                    "hbXPCyt5wXpLvLD2eWElL1hviRfWPi+s5AXrLfHC2ueFlbxgveWXUS1eR5W8YL0lXlj7vLCSF6y3xAtrnxdW8oL1lnhh6/PCRl6w" +
                    "1+5NvLD1eWEjL1hviRe2Pi9s5AXrLfHC1ueFjbxgvSVe2Pq8sJEXrLfEC1ufFzbygvWWeGHr88JGXrDeEi9sfV7YyAvWWzYvFOoF" +
                    "8oL1lnhh6/PCRl6w3hIv7H1e2MkLpq1IvLD3eWEnL1hviRf2Pi/s5AXrLfHC3ueFnbxgvSVe2Pu8sJMXrLfEC3ufF3bygvWWeGHv" +
                    "88JOXrDeEi/sfV7YyQvWW+KFvc8LO3nBesuytsLWRl6w3n7F11YJ20gMbmzLyrahcLYNhAavLlvbhkLbNpAbvLosbhsKc9tAdPDq" +
                    "srttKORtA+nBq8v6tqHwtw0ECK8uG9yGQuE2kCG8uixxGwqL20CM8Oqyx20oRG4DScKryyq3oXC5DYQJry7TRKV/pv85eIx/RQBd" +
                    "GaBJE15dpolKAk0LdKgu00TlgaYIOlSXaaJSQdMFHarLNFHZoKmDDtVlmqiE0DRCh+oyTVROaEqhQ3WZJiotNL3QobpME5UZmmro" +
                    "UF2miUIODdqhvbqsh0bhhwYF0aG6TBOFIhp0RIfqMk0UlmhQEx2qyzRRiKJBU3SoLtNE4YoGZdGhukwThS4a9EWH6jJNFMZoUBkd" +
                    "qss0UUijQWt0qC7TROGNBsXRobpME4U6GnRHe3VZHo3CHg3qo0N1mSYKgTRokA7VZZooHNKgRDpUl2mi0EiDHulQXaaJwiQNqqRD" +
                    "dZkmCpk0aJMO1WWaKHzSoFA6VJdpolBKg07pUF2micIqDWqlQ3WZJgqxNGiW9uqyWhqFWxqUS4fqMk0UemnQLx2qyzRRGKZBxXSo" +
                    "LtNEIZkGLdOhukwThWcaFE2H6jJNFKpp0DUdqss0UdimQd10qC7TRCGcBo3TobpME4VzGpROh+oyTRTaadA77dVl8TQK8zSong7V" +
                    "ZZoo5NOgfTpUl2mi8E+DAupQXaaJQkENOqhDdZkmCgs1qKEO1WWaKETUoIk6VJdponBRgzLqUF2miUJHDfqoQ3WZJgojNaikDtVl" +
                    "miik1KCV2qvLWmoUXmpQTB2qyzRRqKlBN3WoLtNEYacG9dShukwThaAaNFSH6jJNFI5qUFIdqss0UWiqQU91qC7TRGGqBlXVobpM" +
                    "E4WsGrRVh+oyTRS+alBYHarLNFEoq0FntVeXpdUorNWgtjpUl2miEFeD5upQXaaJwl0NyqtDdZkmCn016K8O1WWaKAzWoMI6VJdp" +
                    "opBYgxbrUF2micJjDYqsQ3WZJgqVNeiyDtVlmihs1qDOOlSXaaIQWoNGa68uK61ROK1BqXWoLtNEobUGvdahukwThdkaVFuH6jJN" +
                    "FHJr0G4dqss0UfitQcF1qC7TRKG4Bh3XobpME4XlGtRch+oyTRSia9B0HarLNFG4rkHZdagu00ShuwZ9115dFl6jMF6DyutQXaaJ" +
                    "QnoNWq9DdZkmCu81KL4O1WWaKNTXoPs6VJdporBfg/rrUF2miUKADRqwQ3WZJgoHNijBDtVlmig02KAHO1SXaaIwYYMq7FBdogkp" +
                    "XNhCF7ZVJ9mFLYULW+jCDtUhVydFdaQJr05ydWNRHWnCqxtzdVNRHWnCq5tydXNRHWnCq5tzdUtRHWnCq1tydWtRHWnCq1tzdVtR" +
                    "HWnCq9tydXtRHWnCq8s0UbiwhS5sry67sKVwYQtd2KG6TBOFC1vowg7VZZooXNhCF3aoLtNE4cIWurBDdZkmChe20IUdqss0Ubiw" +
                    "hS7sUF2micKFLXRhh+oyTRQubKELO1SXaaJwYQtd2KG6TBOFC1vowvbqsgtbChe20IUdqss0UbiwhS7sUF2micKFLXRhh+oyTRQu" +
                    "bKELO1SXaaJwYQtd2KG6TBOFC1vowg7VZZooXNhCF3aoLtNE4cIWurBDdZkmChe20IUdqss0UbiwhS5sry67sKVwYQtd2KG6TBOF" +
                    "C1vowg7VZZooXNhCF3aoLtNE4cIWurBDdZkmChe20IUdqss0UbiwhS7sUF2micKFLXRhh+oyTRQubKELO1SXaaJwYQtd2KG6TBOF" +
                    "C1vowvbqsgtbChe20IUdqss0UbiwhS7sUF2micKFLXRhh+oyTRQubKELO1SXaaJwYQtd2KG6TBOFC1vowg7VZZooXNhCF3aoLtNE" +
                    "4cIWurBDdZkmChe20IUdqss0UbiwhS5sry67sKVwYQtd2KG6TBOFC1vowg7VZZooXNhCF3aoLtNE4cIWurBDdZkmChe20IX9Vt3P" +
                    "p9vPzy+PH6/9Ua5fbr6/v7Q+h5ajxYNe2juLXtvRZGzXFmjSS3uCWa/tzYte26FvbdeWY9NLu3tv1/Ze0AfTbwlBH64lgT6cUh3G" +
                    "r/9c6APqOIA+4qKuKb3qW/QhV32Bx3bd9KVZ2nXXX6q8ggYU6HXRn2RoN0S/Btmuk54e2lU1yjJfyfGeS7sC7V/9h/8DcqwFuQ=="
            },
        };
    }
}