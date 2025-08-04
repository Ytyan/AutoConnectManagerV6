using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace AMSAutoConnectionManager
{
    [XmlRoot("configSource")]
    public class ConfigSource
    {
        [XmlNamespaceDeclarations]
        public XmlSerializerNamespaces Xmlns { get; set; }

        [XmlElement("anyType")]
        public List<AnyType> AnyTypes { get; set; } = new List<AnyType>();

        public ConfigSource()
        {
            Xmlns = new XmlSerializerNamespaces();
            Xmlns.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
        }

        public static ConfigSource LoadFromFile(string filePath)
        {
            var serializer = new XmlSerializer(typeof(ConfigSource));
            using (var reader = new StreamReader(filePath))
            {
                return (ConfigSource)serializer.Deserialize(reader);
            }
        }

        public void SaveToFile(string filePath)
        {
            var serializer = new XmlSerializer(typeof(ConfigSource));
            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "    ",
                NewLineOnAttributes = false
            };

            using (var writer = XmlWriter.Create(filePath, settings))
            {
                serializer.Serialize(writer, this, Xmlns);
            }
        }
    }

    public class AnyType
    {
        [XmlAttribute("name", Namespace = "http://www.w3.org/2001/XMLSchema-instance")]
        public string Name { get; set; }

        [XmlElement("TCPsource")]
        public string TCPsource { get; set; } = "127.0.0.1";

        [XmlElement("Host")]
        public string Host { get; set; }

        [XmlElement("Market")]
        public string Market { get; set; }

        [XmlElement("Port")]
        public int Port { get; set; }

        [XmlElement("ConnectAtStart")]
        public bool ConnectAtStart { get; set; }
    }
}