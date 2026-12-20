using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace FrenchiePet
{
    [DataContract]
    internal sealed class AnimationClipDef
    {
        [DataMember(Name = "row")]
        public int Row { get; set; }

        [DataMember(Name = "frames")]
        public int Frames { get; set; }

        [DataMember(Name = "durationsMs")]
        public double[] DurationsMs { get; set; }

        [DataMember(Name = "loop")]
        public bool Loop { get; set; }

        public AnimationClipDef()
        {
            Frames = 4;
            Loop = true;
        }

        public AnimationClipDef(int row, bool loop, params double[] durationsMs)
        {
            Row = row;
            Frames = durationsMs != null && durationsMs.Length > 0 ? durationsMs.Length : 4;
            DurationsMs = durationsMs;
            Loop = loop;
        }

        public double GetFrameDurationMs(int frameIndex)
        {
            if (DurationsMs == null || DurationsMs.Length == 0) return 220.0;
            if (frameIndex < 0) frameIndex = 0;
            double ms = DurationsMs[frameIndex % DurationsMs.Length];
            return ms < 16.0 ? 16.0 : ms;
        }
    }

    [DataContract]
    internal sealed class AnimationManifestData
    {
        [DataMember(Name = "spriteSheet")]
        public string SpriteSheet { get; set; }

        [DataMember(Name = "rows")]
        public int Rows { get; set; }

        [DataMember(Name = "cols")]
        public int Cols { get; set; }

        [DataMember(Name = "clips")]
        public Dictionary<string, AnimationClipDef> Clips { get; set; }
    }

    internal sealed class AnimationManifest
    {
        public string SpriteSheet { get; private set; }
        public int Rows { get; private set; }
        public int Cols { get; private set; }
        private readonly Dictionary<string, AnimationClipDef> _clips;

        private AnimationManifest(string spriteSheet, int rows, int cols, Dictionary<string, AnimationClipDef> clips)
        {
            SpriteSheet = string.IsNullOrEmpty(spriteSheet) ? "frenchie_sheet.png" : spriteSheet;
            Rows = rows > 0 ? rows : SpriteAtlas.Rows;
            Cols = cols > 0 ? cols : SpriteAtlas.Cols;
            _clips = clips ?? CreateDefaultClips();
        }

        public AnimationClipDef GetClip(string key)
        {
            AnimationClipDef clip;
            if (!string.IsNullOrEmpty(key) && _clips.TryGetValue(key, out clip) && clip != null)
            {
                return clip;
            }
            if (_clips.TryGetValue("Idle", out clip) && clip != null)
            {
                return clip;
            }
            return new AnimationClipDef(0, true, 650, 650, 180, 180);
        }

        private static AnimationManifest LoadFromStream(Stream stream, Dictionary<string, AnimationClipDef> defaults)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AnimationManifestData));
            AnimationManifestData data = ser.ReadObject(stream) as AnimationManifestData;
            if (data != null && data.Clips != null)
            {
                foreach (KeyValuePair<string, AnimationClipDef> kvp in data.Clips)
                {
                    if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                    {
                        defaults[kvp.Key] = kvp.Value;
                    }
                }
                return new AnimationManifest(data.SpriteSheet, data.Rows, data.Cols, defaults);
            }
            return null;
        }

        public static AnimationManifest LoadDefaultOrFromDisk(string filePath)
        {
            Dictionary<string, AnimationClipDef> defaults = CreateDefaultClips();
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(filePath);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    {
                        AnimationManifest loaded = LoadFromStream(ms, defaults);
                        if (loaded != null) return loaded;
                    }
                }
                catch
                {
                    // Fall back gracefully to embedded resource or built-in defaults
                }
            }

            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream res = asm.GetManifestResourceStream("animations.json"))
                {
                    if (res != null)
                    {
                        AnimationManifest loaded = LoadFromStream(res, defaults);
                        if (loaded != null) return loaded;
                    }
                }
            }
            catch
            {
            }

            return new AnimationManifest("frenchie_sheet.png", SpriteAtlas.Rows, SpriteAtlas.Cols, defaults);
        }

        public static void SaveDefaultIfMissing(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath) || File.Exists(filePath)) return;
                AnimationManifestData data = new AnimationManifestData
                {
                    SpriteSheet = "frenchie_sheet.png",
                    Rows = SpriteAtlas.Rows,
                    Cols = SpriteAtlas.Cols,
                    Clips = CreateDefaultClips()
                };
                using (MemoryStream ms = new MemoryStream())
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AnimationManifestData));
                    ser.WriteObject(ms, data);
                    File.WriteAllBytes(filePath, ms.ToArray());
                }
            }
            catch
            {
            }
        }

        private static Dictionary<string, AnimationClipDef> CreateDefaultClips()
        {
            Dictionary<string, AnimationClipDef> clips = new Dictionary<string, AnimationClipDef>(StringComparer.OrdinalIgnoreCase);
            clips["Idle"] = new AnimationClipDef(0, true, 1400, 1400, 90, 90);
            clips["Peeking"] = new AnimationClipDef(0, true, 1400, 1400, 90, 90);
            clips["Walk"] = new AnimationClipDef(1, true, 165, 165, 165, 165);
            clips["Run"] = new AnimationClipDef(2, true, 75, 75, 75, 75);
            clips["Sit"] = new AnimationClipDef(3, true, 520, 520, 520, 520);
            clips["Sleep"] = new AnimationClipDef(4, true, 620, 620, 620, 620);
            clips["Jump"] = new AnimationClipDef(5, false, 120, 120, 120, 120);
            clips["Dragging"] = new AnimationClipDef(5, false, 220, 220, 220, 220);
            clips["Falling"] = new AnimationClipDef(5, false, 220, 220, 220, 220);
            clips["Play"] = new AnimationClipDef(6, true, 220, 160, 160, 280);
            clips["Stretch"] = new AnimationClipDef(7, false, 300, 620, 340, 280);
            clips["Dizzy"] = new AnimationClipDef(10, false, 320, 320, 920, 1100);
            clips["Panting"] = new AnimationClipDef(9, true, 175, 175, 175, 175);
            clips["GoingToBedWalk"] = new AnimationClipDef(1, true, 155, 155, 155, 155);
            clips["GoingToBedRun"] = new AnimationClipDef(2, true, 105, 105, 105, 105);
            clips["FetchingChase"] = new AnimationClipDef(2, true, 95, 95, 95, 95);
            clips["FetchingReturn"] = new AnimationClipDef(2, true, 90, 90, 90, 90);
            clips["EatingApproach"] = new AnimationClipDef(2, true, 145, 145, 145, 145);
            clips["EatingBite"] = new AnimationClipDef(8, true, 175, 175, 175, 175);
            clips["CleaningCrumbsWalk"] = new AnimationClipDef(1, true, 145, 145, 145, 145);
            clips["CleaningCrumbsBite"] = new AnimationClipDef(11, true, 160, 160, 160, 160);
            clips["WaitingForFoodWalk"] = new AnimationClipDef(1, true, 420, 420, 420, 420);
            clips["WaitingForFoodSit"] = new AnimationClipDef(3, true, 420, 420, 420, 420);
            clips["CuriousApproach"] = new AnimationClipDef(1, true, 140, 140, 140, 140);
            clips["CuriousArrived"] = new AnimationClipDef(3, true, 480, 480, 480, 480);
            clips["GreetingApproach"] = new AnimationClipDef(2, true, 100, 100, 100, 100);
            clips["GreetingArrived"] = new AnimationClipDef(3, true, 480, 480, 480, 480);
            clips["LaserChase"] = new AnimationClipDef(2, true, 85, 85, 85, 85);
            clips["LaserPounce"] = new AnimationClipDef(5, false, 120, 120, 120, 120);
            clips["LaserMiss"] = new AnimationClipDef(6, false, 110, 110, 180, 180);
            clips["Zoomies"] = new AnimationClipDef(2, true, 72, 72, 72, 72);
            clips["SleepCircling"] = new AnimationClipDef(1, true, 125, 125, 125, 125);
            clips["ButterflyHunt"] = new AnimationClipDef(2, true, 90, 90, 90, 90);
            clips["LickGround"] = new AnimationClipDef(11, true, 165, 165, 165, 165);
            clips["SleepFloor"] = new AnimationClipDef(12, true, 650, 650, 650, 650);
            clips["Digging"] = new AnimationClipDef(13, true, 115, 115, 115, 115);
            clips["Sniffing"] = new AnimationClipDef(14, true, 180, 180, 180, 180);
            clips["Yawn"] = new AnimationClipDef(15, false, 260, 420, 520, 280);
            clips["EarScratch"] = new AnimationClipDef(16, true, 160, 140, 160, 140);
            clips["BellyRoll"] = new AnimationClipDef(17, true, 220, 220, 260, 260);
            return clips;
        }
    }
}
