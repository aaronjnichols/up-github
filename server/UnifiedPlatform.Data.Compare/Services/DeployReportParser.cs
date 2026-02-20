using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnifiedPlatform.Data.Compare.Models;

namespace UnifiedPlatform.Data.Compare.Services
{
    internal interface IDeployReportParser
    {
        IReadOnlyList<SchemaChange> Parse(string reportXmlPath);
    }

    internal sealed class DeployReportParser : IDeployReportParser
    {
        public IReadOnlyList<SchemaChange> Parse(string reportXmlPath)
        {
            if (!File.Exists(reportXmlPath))
            {
                throw new FileNotFoundException($"Deploy report not found: {reportXmlPath}");
            }

            var xml = File.ReadAllText(reportXmlPath);
            return ParseXml(xml);
        }

        private static IReadOnlyList<SchemaChange> ParseXml(string xml)
        {
            var changes = new List<SchemaChange>();

            var doc = new XmlDocument();
            doc.LoadXml(xml);

            var nsManager = new XmlNamespaceManager(doc.NameTable);
            nsManager.AddNamespace("dac", "http://schemas.microsoft.com/sqlserver/dac/DeployReport/2012/02");

            var dataLossIssueIds = CollectDataLossIssueIds(doc, nsManager);

            var operationsNode = doc.SelectSingleNode("//dac:Operations", nsManager);
            if (operationsNode is null)
            {
                return changes;
            }

            foreach (XmlNode operation in operationsNode.ChildNodes)
            {
                if (operation.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                var operationName = operation.Attributes?["Name"]?.Value ?? string.Empty;
                var changeType = ParseChangeType(operationName);

                foreach (XmlNode item in operation.ChildNodes)
                {
                    if (item.NodeType != XmlNodeType.Element || item.LocalName != "Item")
                    {
                        continue;
                    }

                    var value = item.Attributes?["Value"]?.Value ?? string.Empty;
                    var type = item.Attributes?["Type"]?.Value ?? string.Empty;

                    var causesDataLoss = ItemReferencesDataLossIssue(item, dataLossIssueIds);

                    changes.Add(new SchemaChange
                    {
                        ChangeType = changeType,
                        ObjectType = FriendlyTypeName(type),
                        ObjectName = value,
                        CausesDataLoss = causesDataLoss
                    });
                }
            }

            return changes;
        }

        private static HashSet<string> CollectDataLossIssueIds(XmlDocument doc, XmlNamespaceManager nsManager)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var alertNodes = doc.SelectNodes("//dac:Alerts/dac:Alert[@Name='DataIssue']/dac:Issue", nsManager);
            if (alertNodes is null)
            {
                return ids;
            }

            foreach (XmlNode issue in alertNodes)
            {
                var id = issue.Attributes?["Id"]?.Value;
                if (!string.IsNullOrEmpty(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        private static bool ItemReferencesDataLossIssue(XmlNode item, HashSet<string> dataLossIssueIds)
        {
            foreach (XmlNode child in item.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element || child.LocalName != "Issue")
                {
                    continue;
                }

                var id = child.Attributes?["Id"]?.Value;
                if (!string.IsNullOrEmpty(id) && dataLossIssueIds.Contains(id))
                {
                    return true;
                }
            }

            return false;
        }

        private static ChangeType ParseChangeType(string operationName)
        {
            return operationName.ToUpperInvariant() switch
            {
                "CREATE" => ChangeType.Create,
                "ALTER" => ChangeType.Alter,
                "DROP" => ChangeType.Drop,
                _ => ChangeType.Alter
            };
        }

        private static string FriendlyTypeName(string dacType)
        {
            return dacType switch
            {
                "SqlTable" => "Table",
                "SqlColumn" => "Column",
                "SqlIndex" => "Index",
                "SqlPrimaryKeyConstraint" => "Primary Key",
                "SqlForeignKeyConstraint" => "Foreign Key",
                "SqlUniqueConstraint" => "Unique Constraint",
                "SqlDefaultConstraint" => "Default Constraint",
                "SqlCheckConstraint" => "Check Constraint",
                "SqlView" => "View",
                "SqlStoredProcedure" => "Stored Procedure",
                "SqlScalarFunction" => "Function",
                "SqlTableValuedFunction" => "Table-Valued Function",
                "SqlSchema" => "Schema",
                "SqlSequence" => "Sequence",
                "SqlTrigger" => "Trigger",
                "SqlUser" => "User",
                "SqlRole" => "Role",
                _ => dacType.Replace("Sql", string.Empty)
            };
        }
    }
}
