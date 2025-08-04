using System.Collections.Generic;
using System.IO;

namespace AMSAutoConnectionManager
{
    public class AMSAutoConnectionConfig
    {
        public int RefreshTimeInSec { get; set; } = 5;
        public bool AutoSplit { get; set; } = true;
        public List<Instance> Instances { get; set; } = new List<Instance>();

        public static AMSAutoConnectionConfig LoadFromFile(string filePath)
        {
            var config = new AMSAutoConnectionConfig();
            var configSource = ConfigSource.LoadFromFile(filePath);

            foreach (var entry in configSource.AnyTypes)
            {
                if (entry.Name == "Virtual Setup")
                {
                    config.Instances.Add(new Instance
                    {
                        Name = entry.Host,
                        Markets = entry.Market,
                        Port = entry.Port,
                        AutoConnect = entry.ConnectAtStart
                    });
                }
            }

            return config;
        }

        public void SaveToFile(string filePath)
        {
            var configSource = new ConfigSource();

            if (File.Exists(filePath))
            {
                var existingConfig = ConfigSource.LoadFromFile(filePath);
                foreach (var entry in existingConfig.AnyTypes)
                {
                    if (entry.Name != "Virtual Setup")
                    {
                        configSource.AnyTypes.Add(entry);
                    }
                }
            }

            foreach (var instance in this.Instances)
            {
                configSource.AnyTypes.Add(new AnyType
                {
                    Name = "Virtual Setup",
                    Host = instance.Name,
                    Market = instance.Markets,
                    Port = instance.Port,
                    ConnectAtStart = instance.AutoConnect
                });
            }

            configSource.SaveToFile(filePath);
        }
    }

    public class Instance
    {
        public string Name { get; set; } = "";
        public string Markets { get; set; } = "";
        public bool AutoConnect { get; set; } = true;
        public int Port { get; set; } = 0;
    }
}