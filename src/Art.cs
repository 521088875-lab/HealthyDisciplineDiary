using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Collections.Generic;

namespace HealthyDiary {
static class Art {
    static Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
    static Dictionary<int,ImageSource> faceCache=new Dictionary<int,ImageSource>();
    static Dictionary<int,ImageSource> stickerCache=new Dictionary<int,ImageSource>();
    static ImageSource mascotCache;

    public static Brush B(string c){
        if(c==null)return null;
        Brush b;
        if(!palette.TryGetValue(c,out b)){b=(Brush)new BrushConverter().ConvertFromString(c);b.Freeze();palette[c]=b;}
        return b;
    }
    public static Pen P(string c,double w=1){
        return c==null ? null : new Pen(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    }
    static void Path(DrawingContext dc,string d,string fill,string edge,double width){
        dc.DrawGeometry(B(fill),P(edge,width),Geometry.Parse(d));
    }
    const string C="#644231",Pink="#F690A5",Yellow="#FFDE84",White="#FFFAE9";
    public static Image Img(ImageSource src,double w,double h){
        var im=new Image{Source=src,Width=w,Height=h,Stretch=Stretch.Uniform,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.HighQuality);return im;
    }

    // Original minimalist vector mascot illustration (open diary notebook + pen + sprout & stars)
    public static ImageSource Mascot(){
        if(mascotCache!=null)return mascotCache;
        var g=new DrawingGroup();
        using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,260,120));
            // Soft pastel backdrop cloud
            dc.DrawEllipse(B("#FFE3EA"),null,new Point(130,78),96,34);
            dc.DrawEllipse(B("#FFF2D8"),null,new Point(74,66),36,24);
            dc.DrawEllipse(B("#E5F5EC"),null,new Point(188,68),34,22);

            // Open diary cover
            dc.DrawRoundedRectangle(B("#F69FB4"),P(C,3.2),new Rect(52,44,156,64),12,12);
            // Left & right cream pages
            Path(dc,"M60,48 Q95,41 130,50 L130,102 Q95,95 60,101 Z","#FFFDF7",C,2.8);
            Path(dc,"M200,48 Q165,41 130,50 L130,102 Q165,95 200,101 Z","#FFFDF7",C,2.8);
            // Ruled page lines
            for(int i=0;i<3;i++){
                double y=62+i*12;
                dc.DrawLine(P("#E6D2C7",2),new Point(72,y),new Point(116,y+1));
                dc.DrawLine(P("#E6D2C7",2),new Point(144,y+1),new Point(188,y));
            }
            // Bookmark ribbon
            Path(dc,"M122,49 L122,74 L128,69 L134,74 L134,49 Z","#FF7E9D",C,2.2);

            // Little green sprout rising from center top
            Path(dc,"M130,48 Q130,30 130,22",null,"#6FA374",3.2);
            Path(dc,"M130,34 Q112,24 114,14 Q127,15 130,34 Z","#98CA8E",C,2.3);
            Path(dc,"M130,30 Q148,18 147,9 Q134,11 130,30 Z","#B5DF9E",C,2.3);

            // Cute minimalist pencil resting on right page
            dc.PushTransform(new RotateTransform(-26,186,62));
            dc.DrawRoundedRectangle(B("#FFD97D"),P(C,2.6),new Rect(156,56,52,13),5,5);
            Path(dc,"M156,56 L143,62.5 L156,69 Z","#FFF3DC",C,2.4);
            Path(dc,"M147,60.5 L143,62.5 L147,64.5 Z",C,null,0);
            dc.DrawRoundedRectangle(B("#FF9EB5"),P(C,2.4),new Rect(200,56,11,13),4,4);
            dc.Pop();

            // Sparkles & mini heart
            Path(dc,"M44,28 L47,36 55,39 47,42 44,50 41,42 33,39 41,36 Z",Yellow,C,2.0);
            Path(dc,"M214,22 L216,28 222,30 216,32 214,38 212,32 206,30 212,28 Z",Yellow,C,1.8);
            dc.PushTransform(new TranslateTransform(88,24));
            Path(dc,"M0,9 C-13,0 -6,-10 0,-3 C6,-10 13,0 0,9 Z","#FF94AC",C,2.0);
            dc.Pop();
        }
        g.Freeze();
        mascotCache=new DrawingImage(g);
        mascotCache.Freeze();
        return mascotCache;
    }

    // Original minimalist flat-vector app emblem (m=8) and 8 mood icons (m=0..7)
    public static ImageSource Face(int m){
        ImageSource cached;
        if(faceCache.TryGetValue(m,out cached))return cached;
        var g=new DrawingGroup();
        using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,100,90));
            Action<string,string,double> line=(d,f,w)=>Path(dc,d,f,C,w);
            Action<double,double,double,double,string> oval=(x,y,rx,ry,col)=>dc.DrawEllipse(B(col),null,new Point(x,y),rx,ry);

            if(m<0||m>=8){
                // App Logo: Minimalist rounded pastel journal emblem with sprout & smile
                dc.DrawRoundedRectangle(B("#FF9DB2"),P(C,4.2),new Rect(14,12,72,68),18,18);
                dc.DrawRoundedRectangle(B("#FFFDF8"),P(C,3.2),new Rect(22,20,56,52),12,12);
                // Top bookmark tab
                Path(dc,"M58,12 L58,31 L65,26 L72,31 L72,12 Z","#FFD97A",C,2.8);
                // Minimalist friendly face inside journal
                oval(39,46,4.2,4.6,C); oval(61,46,4.2,4.6,C);
                oval(38,44.4,1.3,1.3,"White"); oval(60,44.4,1.3,1.3,"White");
                oval(31,54,5.5,3.2,"#FFB6C6"); oval(69,54,5.5,3.2,"#FFB6C6");
                line("M44,54 Q50,61 56,54",null,3.4);
                // Little sprout accent on top-left
                Path(dc,"M28,12 Q22,2 14,5 Q15,15 28,12 Z","#97CA8A",C,2.6);
                Path(dc,"M28,12 Q35,1 42,6 Q40,15 28,12 Z","#B8E09F",C,2.6);
            } else {
                string[] fills={"#FFF1B8","#FFE1EA","#E2F3E4","#FFDCE7","#E6F3FF","#EAE4FA","#E1EFFA","#FFE2D6"};
                string[] blush={"#FFAD87","#FF9EB6","#F6B3C1","#FF8CA8","#FFB5C5","#C8B7E8","#A9CBE8","#FF8E7B"};
                // Soft minimalist circular badge
                dc.DrawEllipse(B(fills[m]),P(C,4.0),new Point(50,48),35,33);
                // Subtle top highlight
                oval(38,26,9,4.2,"#88FFFFFF");
                // Cheeks
                oval(29,56,6.8,3.8,blush[m]);
                oval(71,56,6.8,3.8,blush[m]);

                // Eyes
                if(m==0){
                    line("M31,46 Q37,37 43,46 M57,46 Q63,37 69,46",null,3.6);
                } else if(m==1){
                    line("M30,47 Q36,39 42,47 M58,47 Q64,39 70,47",null,3.6);
                } else if(m==2){
                    line("M31,46 Q37,53 43,46 M57,46 Q63,53 69,46",null,3.6);
                } else if(m==3){
                    foreach(int x in new[]{36,64}){
                        dc.PushTransform(new TranslateTransform(x,46));
                        Path(dc,"M0,8 C-14,-2 -6,-12 0,-5 C6,-12 14,-2 0,8 Z","#F56E8A",C,2.4);
                        dc.Pop();
                    }
                } else if(m==4){
                    oval(37,46,4.2,4.4,C); oval(63,46,4.2,4.4,C);
                    oval(35.8,44.6,1.3,1.3,"White"); oval(61.8,44.6,1.3,1.3,"White");
                } else if(m==5){
                    dc.DrawLine(P(C,3.8),new Point(31,47),new Point(43,47));
                    dc.DrawLine(P(C,3.8),new Point(57,47),new Point(69,47));
                } else if(m==6){
                    oval(37,48,4.0,4.2,C); oval(63,48,4.0,4.2,C);
                    line("M30,38 L42,35 M70,38 L58,35",null,3.2);
                } else if(m==7){
                    line("M30,41 L42,47 L30,52 M70,41 L58,47 L70,52",null,3.6);
                }

                // Mouth
                if(m==0){
                    Path(dc,"M41,56 L59,56 Q50,70 41,56 Z","#FF8EA6",C,3.0);
                } else if(m==1||m==3){
                    line("M42,57 Q50,66 58,57",null,3.4);
                } else if(m==2){
                    line("M44,58 Q50,62 56,58",null,3.2);
                } else if(m==4){
                    dc.DrawEllipse(B("#FFB2BE"),P(C,2.8),new Point(50,60),4.6,4.2);
                } else if(m==5){
                    dc.DrawLine(P(C,3.2),new Point(44,60),new Point(56,60));
                } else {
                    line("M42,63 Q50,55 58,63",null,3.4);
                }

                // Minimalist mood accent ornament
                if(m==0){
                    Path(dc,"M86,6 L89,14 97,17 89,20 86,28 83,20 75,17 83,14 Z",Yellow,C,2.2);
                    Path(dc,"M13,18 L15,24 21,26 15,28 13,34 11,28 5,26 11,24 Z",Yellow,C,2.0);
                } else if(m==1){
                    Path(dc,"M79,10 L93,5 93,24 C93,31 83,30 85,24 Q86,21 89,22 L89,11 83,13 83,27 C83,34 73,33 75,27 Q76,24 79,25 Z",Pink,C,2.2);
                } else if(m==2){
                    Path(dc,"M14,66 Q26,64 28,76 Q16,79 14,66 Z","#8FC182",C,2.3);
                    Path(dc,"M86,66 Q75,65 73,76 Q84,78 86,66 Z","#B6DC9C",C,2.2);
                } else if(m==3){
                    dc.PushTransform(new TranslateTransform(83,18));
                    Path(dc,"M0,9 C-13,-1 -6,-11 0,-4 C6,-11 13,-1 0,9 Z","#FF85A2",C,2.2);
                    dc.Pop();
                } else if(m==4){
                    Path(dc,"M81,13 Q84,6 90,9 Q95,13 88,18 L88,21 M88,27 L88,27.6",null,"#6AA6CC",4.0);
                } else if(m==5){
                    Path(dc,"M75,10 L86,10 L75,21 L86,21",null,"#7E9EC9",3.2);
                    Path(dc,"M86,21 L94,21 L86,29 L94,29",null,"#9AB6DC",2.7);
                } else if(m==6){
                    Path(dc,"M73,50 Q63,65 73,67 Q83,65 73,50 Z","#89D0F0",C,2.4);
                } else if(m==7){
                    Path(dc,"M76,7 Q80,14 73,14 M86,7 Q82,14 89,14 M73,20 Q80,20 76,27 M89,20 Q82,20 86,27",null,"#E25D6A",3.5);
                }
            }
        }
        g.Freeze();
        var im=new DrawingImage(g);
        im.Freeze();
        faceCache[m]=im;
        return im;
    }

    // 24 original copyright-free minimalist decorative journal stickers
    public static int StickerCount { get { return 24; } }
    public static ImageSource Sticker(int i){
        if(i<0||i>=StickerCount)i=0;
        ImageSource cached;
        if(stickerCache.TryGetValue(i,out cached))return cached;
        var g=new DrawingGroup();
        using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,100,90));
            // Crisp white sticker backing badge
            dc.DrawRoundedRectangle(B("#FFFEFB"),P("#EED8CE",2.2),new Rect(7,6,86,78),20,20);
            switch(i){
                case 0: // Warm Smiling Sun
                    dc.DrawEllipse(B("#FFE07D"),P(C,3.0),new Point(50,45),19,19);
                    for(int k=0;k<8;k++){dc.PushTransform(new RotateTransform(k*45,50,45));dc.DrawLine(P("#E69C3A",3.2),new Point(50,15),new Point(50,21));dc.Pop();}
                    dc.DrawEllipse(B(C),null,new Point(43,43),2.4,2.4);dc.DrawEllipse(B(C),null,new Point(57,43),2.4,2.4);
                    Path(dc,"M45,50 Q50,55 55,50",null,C,2.6);
                    break;
                case 1: // Crescent Moon & Stars
                    Path(dc,"M56,20 A24,24 0 1,0 74,56 A18,18 0 1,1 56,20 Z","#FFE28A",C,2.8);
                    Path(dc,"M68,23 L70,29 76,31 70,33 68,39 66,33 60,31 66,29 Z","#FFD066",C,1.8);
                    break;
                case 2: // Fluffy Cloud
                    Path(dc,"M28,60 C16,60 16,44 27,42 C30,26 52,24 58,36 C68,33 78,42 75,52 C80,58 74,60 68,60 Z","#E8F5FF",C,3.0);
                    dc.DrawEllipse(B("#FFB3C6"),null,new Point(36,51),4,2.3);dc.DrawEllipse(B("#FFB3C6"),null,new Point(62,51),4,2.3);
                    Path(dc,"M45,49 Q49,53 53,49",null,C,2.5);
                    break;
                case 3: // Pastel Rainbow
                    Path(dc,"M20,62 A30,30 0 0,1 80,62",null,"#FF9BB0",6);
                    Path(dc,"M27,62 A23,23 0 0,1 73,62",null,"#FFD97D",6);
                    Path(dc,"M34,62 A16,16 0 0,1 66,62",null,"#99D5B3",6);
                    Path(dc,"M41,62 A9,9 0 0,1 59,62",null,"#9CCBF2",5);
                    break;
                case 4: // Green Sprout
                    dc.DrawLine(P("#6B9E68",4),new Point(50,68),new Point(50,36));
                    Path(dc,"M50,48 Q26,38 28,22 Q46,24 50,48 Z","#9CD18D",C,2.8);
                    Path(dc,"M50,42 Q74,30 72,18 Q55,20 50,42 Z","#BCE29E",C,2.8);
                    dc.DrawEllipse(B("#D8B89E"),P(C,2.2),new Point(50,69),18,4.5);
                    break;
                case 5: // Sakura Blossom
                    for(int k=0;k<5;k++){
                        dc.PushTransform(new RotateTransform(k*72,50,46));
                        Path(dc,"M50,46 C38,34 40,18 50,21 C60,18 62,34 50,46 Z","#FFC3D4",C,2.2);
                        dc.Pop();
                    }
                    dc.DrawEllipse(B("#FFE07D"),P(C,2.2),new Point(50,46),6.5,6.5);
                    break;
                case 6: // Four-Leaf Clover
                    for(int k=0;k<4;k++){
                        dc.PushTransform(new RotateTransform(k*90+45,50,43));
                        Path(dc,"M50,43 C38,30 42,16 50,23 C58,16 62,30 50,43 Z","#92C98A",C,2.2);
                        dc.Pop();
                    }
                    Path(dc,"M50,43 Q52,62 60,72",null,"#5F945B",3.4);
                    break;
                case 7: // Pink Heart
                    Path(dc,"M50,68 C22,50 22,22 40,22 C47,22 50,28 50,32 C50,28 53,22 60,22 C78,22 78,50 50,68 Z","#FF94AD",C,3.0);
                    dc.DrawEllipse(B("#88FFFFFF"),null,new Point(39,34),5.5,3.2);
                    break;
                case 8: // Golden Star
                    Path(dc,"M50,16 L58,36 79,38 63,52 68,72 50,61 32,72 37,52 21,38 42,36 Z","#FFE078",C,2.8);
                    break;
                case 9: // Warm Tea Cup
                    Path(dc,"M26,40 H66 V55 C66,67 26,67 26,55 Z","#DDF0E4",C,2.8);
                    Path(dc,"M66,44 C78,44 78,58 66,58",null,C,3.0);
                    Path(dc,"M38,24 Q42,29 38,34 M50,22 Q54,28 50,34 M60,25 Q64,30 60,34",null,"#E2B39B",2.4);
                    break;
                case 10: // Coffee Mug
                    dc.DrawRoundedRectangle(B("#F4D6B8"),P(C,2.8),new Rect(28,36,38,32),8,8);
                    Path(dc,"M66,43 C77,43 77,58 66,58",null,C,3.0);
                    dc.DrawEllipse(B("#A8734F"),null,new Point(47,52),8,8);
                    Path(dc,"M42,22 Q46,27 42,32 M54,22 Q58,27 54,32",null,"#C89F82",2.4);
                    break;
                case 11: // Strawberry Cake Slice
                    Path(dc,"M22,64 L76,64 L76,42 L22,42 Z","#FFF4D9",C,2.8);
                    Path(dc,"M22,42 L58,24 L76,42 Z","#FFE6EC",C,2.8);
                    dc.DrawLine(P("#FF94AC",4),new Point(24,53),new Point(74,53));
                    dc.DrawEllipse(B("#F45F72"),P(C,2.2),new Point(54,29),6.5,7.5);
                    break;
                case 12: // Open Mini Book
                    Path(dc,"M20,30 Q35,24 50,31 L50,65 Q35,58 20,64 Z","#FFF6E0",C,2.8);
                    Path(dc,"M80,30 Q65,24 50,31 L50,65 Q65,58 80,64 Z","#FFF6E0",C,2.8);
                    dc.DrawLine(P("#E0B8A8",2.4),new Point(27,42),new Point(43,43));
                    dc.DrawLine(P("#E0B8A8",2.4),new Point(27,51),new Point(43,52));
                    dc.DrawLine(P("#E0B8A8",2.4),new Point(57,43),new Point(73,42));
                    break;
                case 13: // Idea Lightbulb
                    Path(dc,"M50,20 C35,20 29,34 37,46 C40,51 41,54 41,58 H59 C59,54 60,51 63,46 C71,34 65,20 50,20 Z","#FFE88A",C,2.8);
                    dc.DrawRoundedRectangle(B("#D5DCE4"),P(C,2.4),new Rect(42,58,16,10),3,3);
                    dc.DrawLine(P("#E69C3A",2.5),new Point(50,11),new Point(50,15));
                    dc.DrawLine(P("#E69C3A",2.5),new Point(24,25),new Point(28,28));
                    dc.DrawLine(P("#E69C3A",2.5),new Point(76,25),new Point(72,28));
                    break;
                case 14: // Music Notes
                    Path(dc,"M38,58 V28 L68,22 V52",null,C,3.5);
                    dc.DrawEllipse(B("#FF94AC"),P(C,2.6),new Point(33,59),8,6);
                    dc.DrawEllipse(B("#FF94AC"),P(C,2.6),new Point(63,53),8,6);
                    break;
                case 15: // Paper Airplane
                    Path(dc,"M18,46 L78,22 L58,68 L44,52 Z","#C7ECDC",C,2.8);
                    dc.DrawLine(P(C,2.4),new Point(78,22),new Point(44,52));
                    break;
                case 16: // Love Envelope
                    dc.DrawRoundedRectangle(B("#FFF2E5"),P(C,2.8),new Rect(20,28,60,38),6,6);
                    Path(dc,"M20,30 L50,51 L80,30",null,C,2.6);
                    Path(dc,"M50,54 C41,47 44,40 50,44 C56,40 59,47 50,54 Z","#FF85A2",C,1.8);
                    break;
                case 17: // Minimalist Camera
                    dc.DrawRoundedRectangle(B("#E8E1F7"),P(C,2.8),new Rect(20,32,60,38),9,9);
                    dc.DrawRoundedRectangle(B("#D7CCF2"),P(C,2.4),new Rect(35,24,20,8),3,3);
                    dc.DrawEllipse(B("#FFFDF9"),P(C,2.8),new Point(50,51),13,13);
                    dc.DrawEllipse(B("#8AB9E6"),P(C,2.0),new Point(50,51),7,7);
                    break;
                case 18: // Ribbon Bow
                    Path(dc,"M50,45 C30,26 18,36 22,52 C26,64 40,56 50,45 Z","#FFA4BC",C,2.8);
                    Path(dc,"M50,45 C70,26 82,36 78,52 C74,64 60,56 50,45 Z","#FFA4BC",C,2.8);
                    Path(dc,"M45,49 L35,70 M55,49 L65,70",null,"#FF85A2",4.2);
                    dc.DrawEllipse(B("#FFD4E0"),P(C,2.6),new Point(50,45),7.5,7.5);
                    break;
                case 19: // Mini Crown
                    Path(dc,"M22,62 L18,32 L36,44 L50,24 L64,44 L82,32 L78,62 Z","#FFE078",C,2.8);
                    dc.DrawEllipse(B("#FF8DA8"),P(C,1.8),new Point(50,49),4.5,4.5);
                    break;
                case 20: // Hourglass
                    dc.DrawLine(P(C,3.5),new Point(28,22),new Point(72,22));
                    dc.DrawLine(P(C,3.5),new Point(28,68),new Point(72,68));
                    Path(dc,"M33,22 L67,22 L50,45 L67,68 L33,68 L50,45 Z","#FFF1D6",C,2.6);
                    Path(dc,"M41,66 L59,66 L50,55 Z","#F4B46C",null,0);
                    break;
                case 21: // Minimalist Compass
                    dc.DrawEllipse(B("#E5F4FA"),P(C,2.8),new Point(50,45),24,24);
                    Path(dc,"M50,28 L56,45 L50,45 L44,45 Z","#F27285",C,2.0);
                    Path(dc,"M50,62 L56,45 L44,45 Z","#89B4D8",C,2.0);
                    break;
                case 22: // Alarm Clock
                    dc.DrawEllipse(B("#FFE3EB"),P(C,2.8),new Point(50,48),21,21);
                    dc.DrawEllipse(B("#FFFDF9"),P(C,2.0),new Point(50,48),15,15);
                    dc.DrawEllipse(B("#FFD878"),P(C,2.4),new Point(32,28),7,6);
                    dc.DrawEllipse(B("#FFD878"),P(C,2.4),new Point(68,28),7,6);
                    dc.DrawLine(P(C,2.6),new Point(50,48),new Point(50,38));
                    dc.DrawLine(P(C,2.6),new Point(50,48),new Point(58,48));
                    break;
                default: // Checkmark Badge
                    dc.DrawEllipse(B("#D8F1DF"),P("#58966C",3.2),new Point(50,45),24,24);
                    Path(dc,"M37,45 L46,55 65,35",null,"#4B875E",4.4);
                    break;
            }
        }
        g.Freeze();
        var im=new DrawingImage(g);
        im.Freeze();
        stickerCache[i]=im;
        return im;
    }

    static Dictionary<string,string> paths=new Dictionary<string,string>{
        {"pen","M14 5 L18 9 M4 19 L5 14 16.7 2.5 Q18 1.2 19.5 2.7 L21 4.2 Q22.4 5.6 21 7 L9 19 4 20 Z M13 21 H21"},
        {"book","M12 6 Q7 2 2 4 L2 19 Q7 17 12 21 Q17 17 22 19 L22 4 Q17 2 12 6 L12 21 M6 8 L9 9 M6 12 L9 13"},
        {"photo","M5 3 H19 Q22 3 22 6 V18 Q22 21 19 21 H5 Q2 21 2 18 V6 Q2 3 5 3 Z M2 17 L8 11 13 16 17 12 22 17 M16 7 A1.5 1.5 0 1 0 16.1 7"},
        {"home","M2 11 L12 2 22 11 M5 9 V21 H10 V15 H14 V21 H19 V9"},
        {"min","M4 12 H20"},{"max","M5 5 H19 V19 H5 Z"},{"restore","M8 6 V4 H20 V16 H18 M4 8 H16 V20 H4Z"},
        {"close","M5 5 L19 19 M19 5 L5 19"},{"left","M15 5 L8 12 15 19"},{"right","M9 5 L16 12 9 19"},{"down","M6 9 L12 15 18 9"},
        {"check","M4 12 L10 18 21 6"},{"more","M4 12 H4.5 M11.8 12 H12.3 M19.5 12 H20"},
        {"heart","M12 21 C7 17 2 14 2 8 C2 2 9 1 12 6 C15 1 22 2 22 8 C22 14 17 17 12 21Z"},
        {"focus","M4 9 V4 H9 M15 4 H20 V9 M20 15 V20 H15 M9 20 H4 V15"},{"return","M9 4 V9 H4 M20 9 H15 V4 M15 20 V15 H20 M4 15 H9 V20"},
        {"calendar","M5 5 H19 Q21 5 21 7 V19 Q21 21 19 21 H5 Q3 21 3 19 V7 Q3 5 5 5 Z M3 10 H21 M8 3 V7 M16 3 V7 M8 14 H9 M14 14 H15 M8 17 H9"},
        {"sticker","M21 14 A9.5 9.5 0 1 0 14 21 Z M14 21 C12 14 15 13 21 14 M8 10 V10.5 M15 10 V10.5 M9 14 Q11 16 12 14"},
        {"trash","M3 6 H21 M6 6 L7 21 H17 L18 6 M9 6 V3 H15 V6 M10 10 V17 M14 10 V17"},
        {"flag","M5 22 V3 Q8 0 13 3 Q16 5 20 3 V14 Q16 16 13 14 Q8 11 5 14"},
        {"search","M18 10.5 A7.5 7.5 0 1 1 3 10.5 A7.5 7.5 0 1 1 18 10.5 M16 16 L22 22"},
        {"clock","M21 12 A9 9 0 1 1 3 12 A9 9 0 1 1 21 12 M12 7 V12 L16 14"},
        {"folder","M2 6 Q2 4 4 4 H9 L12 7 H20 Q22 7 22 9 V18 Q22 20 20 20 H4 Q2 20 2 18Z M3 11 H21"},
        {"save","M4 3 H17 L21 7 V20 Q21 21 20 21 H4 Q3 21 3 20 V4 Z M8 3 V9 H16 V3 M7 21 V14 H17 V21"},
        {"star","M12 2 Q13 11 22 12 Q13 13 12 22 Q11 13 2 12 Q11 11 12 2Z"},
        {"refresh","M21 5 V11 H15 M3 19 V13 H9 M4 9 A8.4 8.4 0 0 1 20 9.5 M20 15 A8.4 8.4 0 0 1 4 14.5"},
        {"add","M3 12 H21 M12 3 V21"}
    };
    public static Image Icon(string name,double size=20,string color=C,string fill=null,double weight=1.9){
        var g=new DrawingGroup();using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
            Path(dc,paths[name],fill,color,name=="more"?3.4:weight);
        }g.Freeze();return Img(new DrawingImage(g),size,size);
    }
    public static Image Sky(int m,double size=23){
        var g=new DrawingGroup();using(var dc=g.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,28,28));
            if(m==0||m==1){
                if(m==1){dc.PushTransform(new TranslateTransform(1,0));dc.PushTransform(new ScaleTransform(.72,.72));}
                dc.DrawEllipse(B("#FFCE5A"),P("#BD7738",1.6),new Point(14,14),7.2,7.2);
                for(int i=0;i<8;i++){
                    dc.PushTransform(new RotateTransform(i*45,14,14));dc.DrawLine(P("#D98E38",2),new Point(14,1),new Point(14,3.5));dc.Pop();
                }
                if(m==1){dc.Pop();dc.Pop();}
            }
            if(m>=1&&m<=4){
                if(m==3||m==4)dc.PushTransform(new TranslateTransform(0,-4));
                Path(dc,"M7 22 C0 22 0 13 6 12 C8 3 20 3 21 12 C28 12 29 22 22 22 Z",m==2?"#CCD8E4":"#F8FDFF","#748CAE",1.8);
                if(m==3||m==4)dc.Pop();
                if(m==3)Path(dc,"M8 21 L6 25 M15 21 L13 25 M22 21 L20 25",null,"#65AAD7",2);
                if(m==4)Path(dc,"M8 21 V22 M14 24 V25 M20 21 V22",null,"#72BBEE",3);
            }
            if(m==5)Path(dc,"M3 10 H14 C23 10 16 0 13 6 M4 14 H21 C30 14 24 4 21 9 M6 18 H17 C23 18 20 27 15 23",null,"#7BA39C",2.2);
        }return Img(new DrawingImage(g),size,size);
    }
    static DrawingBrush Tile(DrawingGroup g,double n){
        var b=new DrawingBrush(g){ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,n,n),TileMode=TileMode.Tile};b.Freeze();return b;
    }
    public static Brush Pattern(int kind){
        var g=new DrawingGroup();double n=kind==0?34:kind==1?28:kind==2?24:22;
        using(var dc=g.Open()){
            dc.DrawRectangle(B(new[]{"#FFF4F6","#FFDBE2","#FFF3D5","#FFEBEF"}[kind]),null,new Rect(0,0,n,n));
            if(kind==0||kind==3){
                dc.DrawEllipse(B(kind==0?"#F6DCE2":"#FFFFFF"),null,new Point(n/2,n/2),kind==0?1.6:2,kind==0?1.6:2);
                if(kind==0)dc.DrawEllipse(B("#FBE9CC"),null,new Point(3,3),1.35,1.35);
            }else if(kind==1){
                dc.DrawRectangle(B("#77F38CA4"),null,new Rect(0,0,n,n/2));dc.DrawRectangle(B("#77F38CA4"),null,new Rect(0,0,n/2,n));
            }else{
                dc.PushClip(new RectangleGeometry(new Rect(0,0,n,n)));
                Path(dc,"M0 0 L12 0 24 12 24 24 Z M0 12 L12 24 H0 Z","#FFBCCD",null,0);dc.Pop();
            }
        }return Tile(g,n);
    }
}
}
