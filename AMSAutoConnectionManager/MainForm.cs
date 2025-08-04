using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

namespace AMSAutoConnectionManager
{
    public partial class MainForm : Form
    {
        private const string ConfigSourcePath = "configSource.xml";
        private AMSAutoConnectionConfig config = new AMSAutoConnectionConfig();

        public MainForm()
        {
            InitializeComponent();
            SetupDataGridViews();
            LoadConfiguration();
            LoadTradersView();
        }

        private void SetupDataGridViews()
        {
            // Main configuration grid
            dataGridView1.AutoGenerateColumns = false;
            dataGridView1.Columns.Clear();
            dataGridView1.Columns.Add("Name", "Instance Name");
            dataGridView1.Columns.Add("Markets", "Markets");
            dataGridView1.Columns.Add("Port", "Port");
            dataGridView1.Columns.Add(new DataGridViewCheckBoxColumn()
            {
                Name = "AutoConnect",
                HeaderText = "Auto Connect"
            });

            // Traders view grid setup remains the same...
        }

        private void LoadConfiguration()
        {
            try
            {
                config = AMSAutoConnectionConfig.LoadFromFile(ConfigSourcePath);
                PopulateConfigurationGrid();

                // These can be moved to configSource.xml if needed
                txtRefreshTime.Text = config.RefreshTimeInSec.ToString();
                chkAutoSplit.Checked = config.AutoSplit;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading configuration: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void PopulateConfigurationGrid()
        {
            dataGridView1.Rows.Clear();
            foreach (var instance in config.Instances)
            {
                dataGridView1.Rows.Add(
                    instance.Name,
                    instance.Markets,
                    instance.Port,
                    instance.AutoConnect);
            }
        }

        private void LoadTradersView()
        {
            try
            {
                string tradersPath = @"C:\Homeware\TraderConfig";
                if (!Directory.Exists(tradersPath))
                {
                    Directory.CreateDirectory(tradersPath);
                    return;
                }

                var configFiles = Directory.GetFiles(tradersPath, "*_configSource.xml");
                var traderConfigs = new List<TraderConfig>();
                var allTraders = new List<string>();
                var instancePorts = new Dictionary<string, Dictionary<string, bool>>(); // Key: "InstanceName:Port", Value: Dictionary<Trader, AutoConnect>

                // First pass: collect all traders and instance-port combinations
                foreach (var file in configFiles)
                {
                    try
                    {
                        var traderConfig = AMSAutoConnectionConfig.LoadFromFile(file);
                        var traderLogin = Path.GetFileName(file).Split('_')[0];
                        allTraders.Add(traderLogin);
                        traderConfigs.Add(new TraderConfig
                        {
                            Login = traderLogin,
                            Config = traderConfig
                        });

                        // Collect instance-port combinations for this trader
                        foreach (var instance in traderConfig.Instances)
                        {
                            var key = $"{instance.Name}:{instance.Port}";
                            if (!instancePorts.ContainsKey(key))
                            {
                                instancePorts[key] = new Dictionary<string, bool>();
                            }
                            instancePorts[key][traderLogin] = instance.AutoConnect;
                        }
                    }
                    catch { /* Skip invalid files */ }
                }

                // Setup DataGridView
                dataGridViewTraders.Columns.Clear();
                dataGridViewTraders.Rows.Clear();

                // Add fixed columns
                dataGridViewTraders.Columns.Add("InstanceName", "Instance Name");
                dataGridViewTraders.Columns.Add("Port", "Port");

                // Add trader columns (sorted)
                var sortedTraders = allTraders.Distinct().OrderBy(t => t).ToList();
                foreach (var trader in sortedTraders)
                {
                    dataGridViewTraders.Columns.Add(new DataGridViewCheckBoxColumn()
                    {
                        Name = trader,
                        HeaderText = trader,
                        ReadOnly = true
                    });
                }

                // Add rows for each instance-port combination
                foreach (var instanceKey in instancePorts.Keys.OrderBy(k => k))
                {
                    var parts = instanceKey.Split(':');
                    var instanceName = parts[0];
                    var port = parts[1];

                    var row = new DataGridViewRow();
                    row.CreateCells(dataGridViewTraders);
                    row.Cells[0].Value = instanceName;
                    row.Cells[1].Value = port;

                    // Set values for each trader
                    foreach (DataGridViewColumn col in dataGridViewTraders.Columns)
                    {
                        if (col.Index >= 2) // Skip first two columns (InstanceName and Port)
                        {
                            var traderName = col.Name;
                            if (instancePorts[instanceKey].TryGetValue(traderName, out bool autoConnect))
                            {
                                row.Cells[col.Index].Value = autoConnect;
                            }
                            else
                            {
                                row.Cells[col.Index].Value = false;
                            }
                        }
                    }

                    dataGridViewTraders.Rows.Add(row);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading traders: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                config.Instances.Clear();

                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (!row.IsNewRow && row.Cells["Name"].Value != null)
                    {
                        int port = 0;
                        if (row.Cells["Port"].Value != null &&
                            !int.TryParse(row.Cells["Port"].Value.ToString(), out port))
                        {
                            MessageBox.Show($"Invalid port number for {row.Cells["Name"].Value}");
                            continue;
                        }

                        config.Instances.Add(new Instance
                        {
                            Name = row.Cells["Name"].Value.ToString(),
                            Markets = row.Cells["Markets"].Value?.ToString() ?? "",
                            Port = port,
                            AutoConnect = (bool)(row.Cells["AutoConnect"].Value ?? false)
                        });
                    }
                }

                config.SaveToFile(ConfigSourcePath);
                LoadTradersView();
                MessageBox.Show("Configuration saved successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving configuration: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SyncWithConfigSource()
        {
            const string configSourcePath = "configSource.xml";

            try
            {
                // Create XML serializer with proper namespaces
                XmlSerializer serializer = new XmlSerializer(typeof(ConfigSource));
                XmlSerializerNamespaces ns = new XmlSerializerNamespaces();
                ns.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");

                // Load or create config source
                ConfigSource configSource;

                if (File.Exists(configSourcePath))
                {
                    using (var reader = new StreamReader(configSourcePath))
                    {
                        configSource = (ConfigSource)serializer.Deserialize(reader);
                    }
                }
                else
                {
                    configSource = new ConfigSource();
                }

                // Process Virtual Setup entries
                var virtualSetups = configSource.AnyTypes
                    .Where(x => x.Name == "Virtual Setup")
                    .ToList();

                var otherTypes = configSource.AnyTypes
                    .Where(x => x.Name != "Virtual Setup")
                    .ToList();

                var existingHosts = virtualSetups
                    .ToDictionary(x => x.Host.ToUpperInvariant(), x => x);

                // Sync with AMS instances
                var newVirtualSetups = new List<AnyType>();

                foreach (var instance in config.Instances)
                {
                    var hostUpper = instance.Name.ToUpperInvariant();

                    if (existingHosts.TryGetValue(hostUpper, out var existingSetup))
                    {
                        existingSetup.ConnectAtStart = instance.AutoConnect;
                    }
                    else
                    {
                        newVirtualSetups.Add(new AnyType
                        {
                            Name = "Virtual Setup",
                            Host = instance.Name,
                            TCPsource = "127.0.0.1", // Default
                            Port = 12345, // Default
                            ConnectAtStart = instance.AutoConnect
                        });
                    }
                }

                // Update config source
                configSource.AnyTypes = virtualSetups
                    .Where(x => config.Instances.Any(i =>
                        i.Name.Equals(x.Host, StringComparison.OrdinalIgnoreCase)))
                    .Concat(newVirtualSetups)
                    .Concat(otherTypes)
                    .ToList();

                // Save with proper XML declaration and namespaces
                var settings = new XmlWriterSettings
                {
                    Indent = true,
                    IndentChars = "    ",
                    NewLineOnAttributes = false
                };

                using (var writer = XmlWriter.Create(configSourcePath, settings))
                {
                    serializer.Serialize(writer, configSource, ns);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error syncing with configSource.xml: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnReconnect_Click(object sender, EventArgs e)
        {
            try
            {
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (!row.IsNewRow && row.Cells["Name"].Value != null)
                    {
                        var instanceName = row.Cells["Name"].Value.ToString();
                        var autoConnect = (bool)(row.Cells["AutoConnect"].Value ?? false);

                        if (autoConnect)
                            ConnectTCP(instanceName);
                        else
                            DisconnectTCP(instanceName);
                    }
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during reconnection: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConnectTCP(string instanceName)
        {
            MessageBox.Show($"Connecting to {instanceName}");
        }

        private void DisconnectTCP(string instanceName)
        {
            MessageBox.Show($"Disconnecting from {instanceName}");
        }

        private class TraderConfig
        {
            public string Login { get; set; }
            public AMSAutoConnectionConfig Config { get; set; }
        }
    }
}