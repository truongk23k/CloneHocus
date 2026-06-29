using System;
using System.Text;
using UnityEngine;
using Hocus.Runtime.Data;

namespace Hocus.Runtime.Serialization
{
    // ── DTOs ──────────────────────────────────────────────────────────────────
    // Internal; only used by LevelSerializer for JSON roundtrips.
    // Clean field names (no _prefix) produce readable JSON output.

    [Serializable]
    internal sealed class LevelDataDto
    {
        public string id;
        public string displayName;
        public int    chapter;
        public int    orderInChapter;
        public int    startNodeId;
        public int    goalNodeId;
        public int    optimalMoves;
        public NodeDataDto[] nodes;
        public EdgeDataDto[] edges;
    }

    [Serializable]
    internal sealed class NodeDataDto
    {
        public int id;
        public int x;
        public int y;
        public int z;
    }

    [Serializable]
    internal sealed class EdgeDataDto
    {
        public int from;
        public int to;
    }

    // ── LevelSerializer ───────────────────────────────────────────────────────

    /// <summary>
    /// Converts <see cref="LevelData"/> to and from two portable formats:
    /// <list type="bullet">
    ///   <item>JSON — human-readable; preserves all fields including displayName.</item>
    ///   <item>Compact string — minimal pipe-delimited format for level sharing.</item>
    /// </list>
    /// Both formats round-trip all graph data losslessly.
    /// <c>displayName</c> is intentionally omitted from the compact format.
    /// </summary>
    public sealed class LevelSerializer
    {
        // ── JSON ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Serializes <paramref name="levelData"/> to a pretty-printed JSON string.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="levelData"/> is <c>null</c>.
        /// </exception>
        public string ToJson(LevelData levelData)
        {
            if (levelData == null) throw new ArgumentNullException(nameof(levelData));
            return JsonUtility.ToJson(ToDto(levelData), prettyPrint: true);
        }

        /// <summary>
        /// Deserializes a JSON string produced by <see cref="ToJson"/> back into
        /// a new <see cref="LevelData"/> ScriptableObject instance.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="json"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="json"/> cannot be parsed.
        /// </exception>
        public LevelData FromJson(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));

            var dto = JsonUtility.FromJson<LevelDataDto>(json);
            if (dto == null)
                throw new ArgumentException(
                    "Failed to deserialize JSON: result was null.", nameof(json));

            return FromDto(dto);
        }

        // ── Compact string ────────────────────────────────────────────────────
        //
        // Format:
        //   {id}|{chapter}|{order}|{start}|{goal}|{optimal}|N[{nodes}]|E[{edges}]
        //
        // Nodes (inside N[...]):  nodeId:x,y,z  separated by ;
        // Edges (inside E[...]):  from-to        separated by ;
        //
        // Example:
        //   ch1_lv001|1|1|0|2|2|N[0:0,0,0;1:1,0,0;2:1,1,0]|E[0-1;1-2]

        /// <summary>
        /// Encodes <paramref name="levelData"/> into the compact pipe-delimited
        /// shareable format. <c>displayName</c> is not included.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="levelData"/> is <c>null</c>.
        /// </exception>
        public string ToCompactString(LevelData levelData)
        {
            if (levelData == null) throw new ArgumentNullException(nameof(levelData));

            NodeData[] nodes = levelData.Nodes ?? Array.Empty<NodeData>();
            EdgeData[] edges = levelData.Edges ?? Array.Empty<EdgeData>();

            var sb = new StringBuilder();

            sb.Append(levelData.Id ?? string.Empty);
            sb.Append('|');
            sb.Append(levelData.Chapter);
            sb.Append('|');
            sb.Append(levelData.OrderInChapter);
            sb.Append('|');
            sb.Append(levelData.StartNodeId);
            sb.Append('|');
            sb.Append(levelData.GoalNodeId);
            sb.Append('|');
            sb.Append(levelData.OptimalMoves);
            sb.Append("|N[");

            for (int i = 0; i < nodes.Length; i++)
            {
                if (i > 0) sb.Append(';');
                Vector3Int p = nodes[i].GridPosition;
                sb.Append(nodes[i].Id); sb.Append(':');
                sb.Append(p.x);        sb.Append(',');
                sb.Append(p.y);        sb.Append(',');
                sb.Append(p.z);
            }

            sb.Append("]|E[");

            for (int i = 0; i < edges.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(edges[i].FromNodeId);
                sb.Append('-');
                sb.Append(edges[i].ToNodeId);
            }

            sb.Append(']');
            return sb.ToString();
        }

        /// <summary>
        /// Decodes a compact string produced by <see cref="ToCompactString"/>
        /// into a new <see cref="LevelData"/> ScriptableObject instance.
        /// <c>displayName</c> is not present in the format and defaults to
        /// an empty string.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="compact"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="FormatException">
        /// Thrown when <paramref name="compact"/> does not conform to the
        /// expected pipe-delimited format.
        /// </exception>
        public LevelData FromCompactString(string compact)
        {
            if (compact == null) throw new ArgumentNullException(nameof(compact));

            // ── Split header ──────────────────────────────────────────────────
            string[] parts = compact.Split('|');
            if (parts.Length != 8)
                throw new FormatException(
                    $"Expected 8 '|'-separated parts, got {parts.Length}.");

            string id = parts[0];

            if (!int.TryParse(parts[1], out int chapter))
                Malformed("chapter", parts[1]);
            if (!int.TryParse(parts[2], out int orderInChapter))
                Malformed("orderInChapter", parts[2]);
            if (!int.TryParse(parts[3], out int startNodeId))
                Malformed("startNodeId", parts[3]);
            if (!int.TryParse(parts[4], out int goalNodeId))
                Malformed("goalNodeId", parts[4]);
            if (!int.TryParse(parts[5], out int optimalMoves))
                Malformed("optimalMoves", parts[5]);

            // ── Parse N[...] ──────────────────────────────────────────────────
            string nodesSection = parts[6];
            if (!nodesSection.StartsWith("N[") || !nodesSection.EndsWith("]"))
                throw new FormatException(
                    $"Expected nodes section 'N[...]', got '{nodesSection}'.");

            string nodesInner = nodesSection.Substring(2, nodesSection.Length - 3);

            NodeData[] nodes;
            if (string.IsNullOrEmpty(nodesInner))
            {
                nodes = Array.Empty<NodeData>();
            }
            else
            {
                string[] nodeTokens = nodesInner.Split(';');
                nodes = new NodeData[nodeTokens.Length];
                for (int i = 0; i < nodeTokens.Length; i++)
                    nodes[i] = ParseNodeToken(nodeTokens[i]);
            }

            // ── Parse E[...] ──────────────────────────────────────────────────
            string edgesSection = parts[7];
            if (!edgesSection.StartsWith("E[") || !edgesSection.EndsWith("]"))
                throw new FormatException(
                    $"Expected edges section 'E[...]', got '{edgesSection}'.");

            string edgesInner = edgesSection.Substring(2, edgesSection.Length - 3);

            EdgeData[] edges;
            if (string.IsNullOrEmpty(edgesInner))
            {
                edges = Array.Empty<EdgeData>();
            }
            else
            {
                string[] edgeTokens = edgesInner.Split(';');
                edges = new EdgeData[edgeTokens.Length];
                for (int i = 0; i < edgeTokens.Length; i++)
                    edges[i] = ParseEdgeToken(edgeTokens[i]);
            }

            return BuildLevelData(
                id, displayName: string.Empty,
                chapter, orderInChapter,
                nodes, edges,
                startNodeId, goalNodeId, optimalMoves);
        }

        // ── Private: DTO conversion ───────────────────────────────────────────

        private static LevelDataDto ToDto(LevelData levelData)
        {
            NodeData[] nodes = levelData.Nodes ?? Array.Empty<NodeData>();
            EdgeData[] edges = levelData.Edges ?? Array.Empty<EdgeData>();

            var nodeDtos = new NodeDataDto[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector3Int p = nodes[i].GridPosition;
                nodeDtos[i] = new NodeDataDto { id = nodes[i].Id, x = p.x, y = p.y, z = p.z };
            }

            var edgeDtos = new EdgeDataDto[edges.Length];
            for (int i = 0; i < edges.Length; i++)
            {
                edgeDtos[i] = new EdgeDataDto
                {
                    from = edges[i].FromNodeId,
                    to   = edges[i].ToNodeId
                };
            }

            return new LevelDataDto
            {
                id             = levelData.Id           ?? string.Empty,
                displayName    = levelData.DisplayName  ?? string.Empty,
                chapter        = levelData.Chapter,
                orderInChapter = levelData.OrderInChapter,
                startNodeId    = levelData.StartNodeId,
                goalNodeId     = levelData.GoalNodeId,
                optimalMoves   = levelData.OptimalMoves,
                nodes          = nodeDtos,
                edges          = edgeDtos
            };
        }

        private static LevelData FromDto(LevelDataDto dto)
        {
            NodeData[] nodes;
            if (dto.nodes == null || dto.nodes.Length == 0)
            {
                nodes = Array.Empty<NodeData>();
            }
            else
            {
                nodes = new NodeData[dto.nodes.Length];
                for (int i = 0; i < dto.nodes.Length; i++)
                {
                    NodeDataDto n = dto.nodes[i];
                    nodes[i] = new NodeData(n.id, new Vector3Int(n.x, n.y, n.z));
                }
            }

            EdgeData[] edges;
            if (dto.edges == null || dto.edges.Length == 0)
            {
                edges = Array.Empty<EdgeData>();
            }
            else
            {
                edges = new EdgeData[dto.edges.Length];
                for (int i = 0; i < dto.edges.Length; i++)
                {
                    EdgeDataDto e = dto.edges[i];
                    edges[i] = new EdgeData(e.from, e.to);
                }
            }

            return BuildLevelData(
                dto.id, dto.displayName,
                dto.chapter, dto.orderInChapter,
                nodes, edges,
                dto.startNodeId, dto.goalNodeId, dto.optimalMoves);
        }

        // ── Private: LevelData construction ──────────────────────────────────

        /// <summary>
        /// Constructs a new <see cref="LevelData"/> instance from raw parts by
        /// building an internal-field-name JSON string and using
        /// <see cref="JsonUtility.FromJsonOverwrite"/>. This avoids modifying
        /// <see cref="LevelData"/> for a factory method.
        /// </summary>
        private static LevelData BuildLevelData(
            string id, string displayName,
            int chapter, int orderInChapter,
            NodeData[] nodes, EdgeData[] edges,
            int startNodeId, int goalNodeId, int optimalMoves)
        {
            var nodeParts = new string[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector3Int p = nodes[i].GridPosition;
                nodeParts[i] =
                    $"{{\"_id\":{nodes[i].Id}," +
                    $"\"_gridPosition\":{{\"x\":{p.x},\"y\":{p.y},\"z\":{p.z}}}}}";
            }

            var edgeParts = new string[edges.Length];
            for (int i = 0; i < edges.Length; i++)
            {
                edgeParts[i] =
                    $"{{\"_fromNodeId\":{edges[i].FromNodeId}," +
                    $"\"_toNodeId\":{edges[i].ToNodeId}}}";
            }

            string levelJson =
                $"{{" +
                $"\"_id\":\"{EscapeJson(id)}\"," +
                $"\"_displayName\":\"{EscapeJson(displayName)}\"," +
                $"\"_chapter\":{chapter}," +
                $"\"_orderInChapter\":{orderInChapter}," +
                $"\"_startNodeId\":{startNodeId}," +
                $"\"_goalNodeId\":{goalNodeId}," +
                $"\"_optimalMoves\":{optimalMoves}," +
                $"\"_nodes\":[{string.Join(",", nodeParts)}]," +
                $"\"_edges\":[{string.Join(",", edgeParts)}]" +
                $"}}";

            var level = ScriptableObject.CreateInstance<LevelData>();
            JsonUtility.FromJsonOverwrite(levelJson, level);
            return level;
        }

        // ── Private: compact string parsing ──────────────────────────────────

        private static NodeData ParseNodeToken(string token)
        {
            // Format: "id:x,y,z"
            int colonIdx = token.IndexOf(':');
            if (colonIdx < 1)
                throw new FormatException($"Invalid node token '{token}'.");

            if (!int.TryParse(token.Substring(0, colonIdx), out int nodeId))
                throw new FormatException($"Non-integer node id in token '{token}'.");

            string posStr = token.Substring(colonIdx + 1);
            string[] coords = posStr.Split(',');
            if (coords.Length != 3)
                throw new FormatException(
                    $"Expected 3 coordinates in token '{token}', got {coords.Length}.");

            if (!int.TryParse(coords[0], out int x) ||
                !int.TryParse(coords[1], out int y) ||
                !int.TryParse(coords[2], out int z))
                throw new FormatException($"Non-integer coordinate in node token '{token}'.");

            return new NodeData(nodeId, new Vector3Int(x, y, z));
        }

        private static EdgeData ParseEdgeToken(string token)
        {
            // Format: "from-to"
            int dashIdx = token.IndexOf('-');
            if (dashIdx < 1)
                throw new FormatException($"Invalid edge token '{token}'.");

            if (!int.TryParse(token.Substring(0, dashIdx), out int from))
                throw new FormatException($"Non-integer from-node in edge token '{token}'.");

            if (!int.TryParse(token.Substring(dashIdx + 1), out int to))
                throw new FormatException($"Non-integer to-node in edge token '{token}'.");

            return new EdgeData(from, to);
        }

        // ── Private: utilities ────────────────────────────────────────────────

        /// <summary>
        /// Minimal JSON string escaper. Handles the characters that appear in
        /// level IDs (<c>ch1_lv001</c>) and display names. For a full implementation,
        /// extend to cover all JSON control characters.
        /// </summary>
        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        /// <summary>Throws <see cref="FormatException"/> for a malformed field.</summary>
        private static void Malformed(string field, string value)
        {
            throw new FormatException($"Invalid {field}: '{value}'.");
        }
    }
}
