using System.IO;
using System.Text;
using UnityEngine;

namespace StreetVR
{
    /// <summary>
    /// Buffered CSV writer for questionnaire and session data.
    /// Android path: /sdcard/Android/data/com.clawsgo.streetvr/files/
    /// </summary>
    public class CsvLogger : MonoBehaviour
    {
        private string path;
        private readonly StringBuilder buffer = new StringBuilder();

        public string FilePath => path;

        private void Awake()
        {
            path = Path.Combine(Application.persistentDataPath, "responses.csv");
            if (!File.Exists(path))
                buffer.AppendLine("participant_id,scheme,viewpoint,item,score,reaction_ms,timestamp");
        }

        public void Log(string participantId, string scheme, string viewpoint, string item, int score, long reactionMs)
        {
            buffer.AppendLine($"{participantId},{scheme},{viewpoint},{item},{score},{reactionMs},{System.DateTime.UtcNow:O}");
        }

        public void Flush()
        {
            if (buffer.Length == 0)
                return;

            File.AppendAllText(path, buffer.ToString());
            buffer.Clear();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Flush();
        }

        private void OnApplicationQuit()
        {
            Flush();
        }
    }
}
