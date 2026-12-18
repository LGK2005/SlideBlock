using System;

namespace GlideLab
{
    // This data also drives the level picker. Gameplay creates fresh pieces for each attempt.
    [Serializable]
    public sealed class LevelData
    {
        public string title;
        public int seconds;
        public string tip;
        public string[] grid;
        public GateData[] gates;

        [Serializable]
        public sealed class GateData
        {
            public string color;
            public string side;
            public int start;
            public int span; // 0 or omitted = fit the widest piece of this color.
        }

        public static LevelData FromJson(string json,string source)
        {
            try{
#if UNITY_5_3_OR_NEWER
                var data=UnityEngine.JsonUtility.FromJson<LevelData>(json);
#else
                // The standalone .NET checks run without Unity assemblies.
                var data=System.Text.Json.JsonSerializer.Deserialize<LevelData>(json,
                    new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
#endif
                if(data==null||string.IsNullOrWhiteSpace(data.title)||data.seconds<1)
                    throw new FormatException("Expected a title and a positive time limit");
                if(data.grid==null||data.grid.Length<2||data.grid.Length>8||
                    data.grid[0]==null||data.grid[0].Length<2||data.grid[0].Length>8||
                    Array.Exists(data.grid,row=>row==null||row.Length!=data.grid[0].Length))
                    throw new FormatException("Expected a rectangular grid from 2x2 to 8x8");
                if(data.gates==null||data.gates.Length==0)throw new FormatException("Missing gates");
                return data;
            }catch(Exception ex){
                throw new FormatException(source+" - "+ex.Message,ex);
            }
        }
    }
}
