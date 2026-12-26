using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MusicBox
{
    public static class FourChecks
    {
        static readonly Vector2Int R = Vector2Int.right, L = Vector2Int.left, U = Vector2Int.up;
        static Vector2Int Cell(int x, int y) => new Vector2Int(x, y);

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Music Box: " + message);
        }

        static LevelDefinition Load(string id, int number, int degrees)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(
                $"Assets/MusicBox/Levels/{id.Substring(0,2)}/{id}.asset");
            Check(level && level.number == number && level.size == (id=="CN_01" ? Cell(3,3) : Cell(6,6)), id + " level");
            Check(level.theme && level.theme.music, id + " theme and sound bank");
            var theme = level.theme;
            var music = theme.music;
            Check(theme.frame && theme.gate && theme.title, id + " frame, goal and label");
            Check(theme.idleNotes.Length == degrees && theme.litNotes.Length == degrees &&
                  theme.idleNotes.All(s => s != null) && theme.litNotes.All(s => s != null), id + " plaques");
            Check(music.degreesPerOctave == degrees && music.rowStride == 2, id + " scale");
            Check(music.playerNotes.Length >= 16 && music.replayNotes.Length >= 16 &&
                  music.knock && music.ending, id + " sound bank");
            for (int y = 1; y <= 6; y++)
            for (int x = 1; x <= 6; x++)
            {
                int i = x - 1 + 2 * (y - 1);
                Check(music.PitchIndex(Cell(x,y)) == i && music.DegreeAt(Cell(x,y)) == i % degrees &&
                      music.Note(i, false) && music.Note(i, true), id + " note " + i);
            }
            return level;
        }

        static ScoreModel Play(LevelDefinition level, params Vector2Int[] moves)
        {
            var score = new ScoreModel(level);
            foreach (var move in moves) score.Append(move);
            return score;
        }

        static void CheckConductor(LevelDefinition level)
        {
            Check(level.conductor == Cell(2,2) && level.start == Cell(1,1) && level.goal == Cell(4,4)
                  && level.cutLimit == 2, "conductor layout");
            var echoOnly = Play(level,Vector2Int.down,R,L,U);
            echoOnly.ToggleCut(0);
            Check(echoOnly.EchoAt(4) == level.conductor && echoOnly.CutLimit == 0 &&
                  !echoOnly.IsCut(0), "only player picks up the conductor");
            var m = Play(level,U,R,R,U);
            Check(m.Position == Cell(3,3) && m.RemainingCuts == 2 && !m.WouldWin, "first pickup");
            m.ToggleCut(2);
            m.ToggleCut(0);
            Check(m.WouldWin && m.RemainingCuts == 0 && m.EchoAt(1) == Cell(3,4)
                  && m.EchoAt(2) == m.EchoAt(1) && m.EchoAt(3) == level.goal && m.EchoAt(4) == level.goal
                  && m.Position == Cell(3,3), "rests on echo beats two and four");
            m.ToggleCut(1);
            Check(!m.IsCut(1) && m.WouldWin, "cut limit");
            m.ToggleCut(0);
            Check(!m.WouldWin && m.RemainingCuts == 1, "restore one beat");
            m.Undo();
            Check(m.WouldWin, "undo restore");
            m.Swap(1,2);
            Check(m.IsCut(1) && !m.IsCut(2) && m.WouldWin, "same direction swap");
            m.Swap(1,2);
            m.Replace(2,L);
            Check(m.IsCut(2) && m.Direction(2) == L, "replace preserves cut");
            m.Insert(2,R);
            Check(!m.IsCut(2) && m.IsCut(3), "insert before cut");
            m.Delete(3);
            Check(m.RemainingCuts == 1 && m.IsCut(0), "delete refunds cut");
            m.Undo();m.Undo();m.Undo();
            Check(m.WouldWin && m.IsCut(2), "restore edits");
            m.Replace(0,R);
            Check(m.CutLimit == 0 && !m.IsCut(0) && !m.IsCut(2), "missed conductor clears all cuts");
            m.Undo();
            Check(m.WouldWin && m.CutLimit == 2, "undo missed conductor");
            m.Redo();m.Append(L);m.Append(L);
            Check(m.Position == level.conductor && m.RemainingCuts == 2 && !m.IsCut(2),
                  "new pickup does not inherit cleared marks");
            m.ToggleCut(3);m.Append(R);m.Append(L);
            Check(m.RemainingCuts == 1 && m.IsCut(3), "repeat pickup does not stack");
            m.Clear();
            Check(m.Count == 0 && m.CutLimit == 0, "clear conductor");
            m.Undo();
            Check(m.RemainingCuts == 1 && m.IsCut(3), "undo clear conductor");
            m.ToggleCut(6);
            for(int i=0;i<5;i++)m.Append(R);
            m.Swap(6,12);
            Check(m.IsCut(12) && !m.IsCut(6), "cut follows cross-page swap");
            m.Undo();
            Check(m.IsCut(6), "undo cross-page swap");

            int wins=0;
            for(int a=0;a<4;a++)
            for(int b=a+1;b<4;b++)
            {
                var variation=Play(level,U,R,R,U);
                variation.ToggleCut(a);variation.ToggleCut(b);
                if(variation.WouldWin)wins++;
            }
            Check(wins==4, "four winning rhythms");
        }

        [MenuItem("Tools/Music Box/Check manual stages and originals")]
        static void RunMenu() => Debug.Log(Run());

        public static string Run()
        {
            var cn = Load("CN_01", 1, 5);
            var eg = Load("EG_02", 2, 7);
            var ct = Load("CT_03", 3, 7);
            var conductor = Load("JP_04", 4, 5);
            var jp = Load("JP_05", 5, 5);
            CheckConductor(conductor);

            Check(Play(cn,R,U).WouldWin && Play(cn,U,R).WouldWin, "both CN solutions");
            var locked = Play(eg,L,U);
            Check(locked.EchoAt(2) == eg.goal && !locked.WouldWin, "goal requires key");
            var key = Play(eg,R,U,L,L);
            Check(!key.EchoState(2).hasKey && key.EchoState(3).hasKey &&
                  key.EchoAt(3) == eg.key && key.WouldWin, "replay pickup");
            key.Delete(0);
            Check(!key.WouldWin, "editing invalidates key solution");
            key.Undo();
            Check(key.WouldWin, "undo pickup edit");
            var early = Play(eg,L,L,L,U,U);
            Check(early.PlayerState(5).hasKey && early.EchoState(0).hasKey, "player pickup");
            early.Undo();
            Check(!early.PlayerState(4).hasKey && !early.EchoState(0).hasKey, "undo pickup");
            early.Redo();
            Check(early.PlayerState(5).hasKey, "redo pickup");

            var door = Play(ct,R,R,R);
            Check(door.PlayerState(3).entry == Cell(4,1) && door.Position == Cell(2,4) &&
                  door.EchoState(0).entry == default && door.WouldWin, "portal and no bounce");
            door.Append(R);
            door.Append(L);
            Check(door.PlayerState(5).entry == Cell(2,4) && door.Position == Cell(4,1) &&
                  door.EchoState(2).entry == Cell(4,1) && door.EchoAt(2) == Cell(2,4), "portal reentry both ways");
            var wall = Play(ct,R,R,R,R,L,Vector2Int.down);
            Check(wall.Position == Cell(4,1) && wall.PlayerState(6).entry == default, "blocked exit");

            int top = Array.IndexOf(jp.stones, Cell(2,3));
            int right = Array.IndexOf(jp.stones, Cell(4,2));
            Check(top >= 0 && right >= 0 && jp.stones.Length == 7, "stone layout");
            var rock = Play(jp,U,U,R);
            Check(rock.PlayerAt(1) == rock.PlayerAt(2) && rock.PlayerState(2).broken == Cell(2,3) &&
                  !rock.PlayerState(1).IsBroken(top) && rock.EchoState(0).IsBroken(top), "player breaks stone");
            Check(rock.EchoAt(0) == rock.EchoAt(1) && rock.EchoState(1).broken == Cell(4,2) &&
                  !rock.PlayerState(3).IsBroken(right) && rock.EchoState(1).IsBroken(right) &&
                  rock.WouldWin, "echo breaks stone");
            rock.Swap(0,2);
            Check(rock.PlayerState(1).broken == Cell(3,1) && rock.EchoAt(1) == Cell(2,3) &&
                  rock.EchoState(1).broken == default && rock.WouldWin, "pass through broken stone");
            rock.Replace(0,U);
            Check(!rock.WouldWin, "replace");
            rock.Undo();
            Check(rock.WouldWin, "undo replace");
            rock.Clear();
            Check(!rock.EchoState(0).IsBroken(top) && !rock.WouldWin, "reset stones");
            rock.Undo();
            Check(rock.WouldWin, "restore prior stone state");
            return "PASS - original layouts and CN tutorial, key condition, portal reentry, four rest rhythms, edit history, stone revisions";
        }
    }
}
