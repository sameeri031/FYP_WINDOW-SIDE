using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Task1
{


    public partial class ADVANCE_SEARCH : Form
    {

        private List<(string Url, dynamic Meta)> matchedMetadata = new List<(string, dynamic)>();
        public List<string> AllImages;
        public Dictionary<string, dynamic> MetadataCache;
        string baseUrl = "http://127.0.0.1:8000/photos/";
        private List<string> currentFiltered = new List<string>();
        public List<string> ResultImages = new();

        public ADVANCE_SEARCH(List<string> allImages, Dictionary<string, dynamic> metadataCache)
        {
            InitializeComponent();
            AllImages = allImages;
            MetadataCache = metadataCache;

            LoadPersonsFromServer();
            LoadEventFromServer();

        }
        private async void LoadPersonsFromServer()
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    var json = await client.GetStringAsync("http://127.0.0.1:8000/persons/");
                    var persons = JsonConvert.DeserializeObject<List<string>>(json);

                    foreach (var p in persons)
                        checkedListBox1.Items.Add(p);
                }
            }
            catch
            {
                MessageBox.Show("Error loading persons from server!");
            }
        }
        private async void LoadEventFromServer()
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    var json = await client.GetStringAsync("http://127.0.0.1:8000/event/");
                    var events = JsonConvert.DeserializeObject<List<string>>(json);

                    foreach (var p in events)
                        comboBox1.Items.Add(p);
                }
            }
            catch
            {
                MessageBox.Show("Error loading persons from server!");
            }
        }



        private void label5_Click(object sender, EventArgs e)
        {

        }

        private void tbevent_TextChanged(object sender, EventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private async void button7_Click(object sender, EventArgs e)
        {
            string eventQuery = comboBox1.SelectedItem?.ToString() ?? "";

            string locationQuery = textBox2.Text.Trim().ToLower() ?? "";
            var selectedPersons = checkedListBox1.CheckedItems
        .Cast<string>()
        .Select(p => p.ToLower())
        .ToList();


            DateTime fromDate = dateTimePicker1.Value.Date;
            DateTime toDate = dateTimePicker2.Value.Date;

            // Selected persons

            ResultImages.Clear();

            //    foreach (string img in AllImages)
            //    {
            //        MessageBox.Show("1");

            //        if (!MetadataCache.TryGetValue(img, out dynamic meta))
            //            continue;
            //        MessageBox.Show("3  ");
            //        string eventMeta = meta.event_name?.ToString()?.ToLower() ?? "";
            //        string locationMeta = meta.location?.ToString()?.ToLower() ?? "";
            //        string dateStr = meta.date ?? "";
            //        DateTime photoDate = DateTime.TryParse(dateStr, out var d) ? d : DateTime.MinValue;
            //        // List<string> personsMeta = meta.persons?.ToObject<List<string>>()?.Select(p => p.ToLower()).ToList() ?? new List<string>();

            //        List<string> personsMeta = meta.persons?.ToObject<List<string>>() ?? new List<string>();
            //        MessageBox.Show(eventMeta + "  " + locationMeta + " " + personsMeta);
            //        bool match =
            //            eventMeta.Contains(eventQuery) &&
            //            locationMeta.Contains(locationQuery) &&
            //            //(photoDate >= fromDate && photoDate <= toDate) &&
            //            (selectedPersons.Count == 0 || selectedPersons.All(p => personsMeta.Contains(p)));

            //        if (match)
            //            ResultImages.Add(img);
            //    }
            //    MessageBox.Show("AllImages: " + AllImages.Count + ", ResultImages: " + ResultImages.Count);


            //    // --- Clear previous images ---
            //    flowLayoutPanel1.Controls.Clear();

            //    // --- Display matched images ---
            //    await DisplayImages(ResultImages);
            //}
            string eventQueryLC = eventQuery.ToLower();
            string locationQueryLC = locationQuery.ToLower();

            foreach (var filename in AllImages)
            {
                string imageUrl = baseUrl + filename;
                string metaJson = await GetMetadataAsync(imageUrl);

                if (!string.IsNullOrWhiteSpace(metaJson))
                {
                    dynamic meta = JsonConvert.DeserializeObject(metaJson);

                    string eventMeta = meta.Event?.ToString()?.ToLower() ?? "";
                    string locationMeta = meta.Location?.ToString()?.ToLower() ?? "";
                    string dateStr = meta.Date?.ToString() ?? "";
                    DateTime photoDate = DateTime.TryParse(dateStr, out var d) ? d : DateTime.MinValue;

                    List<string> personsMeta = new List<string>();

                    if (meta.Person != null)
                    {
                        if (meta.Person is JArray jArray)
                        {
                            // It's an array of persons
                            personsMeta = jArray.Select(p => p.ToString().ToLower()).ToList();
                        }
                        else
                        {
                            // It's a single person
                            personsMeta.Add(meta.Person.ToString().ToLower());
                        }
                    }
                    // MessageBox.Show(meta.Person.toString() + meta.Event.toString());
                    bool match =
                        (string.IsNullOrEmpty(eventQueryLC) || eventMeta.Contains(eventQueryLC)) ||
                        (string.IsNullOrEmpty(locationQueryLC) || locationMeta.Contains(locationQueryLC)) ||
                        //(photoDate >= fromDate && photoDate <= toDate) &&
                        (selectedPersons.Count == 0 || selectedPersons.All(p => personsMeta.Contains(p)));

                    if (match)
                    {
                        matchedMetadata.Add((imageUrl, meta));
                    }
                }
            }

            if (matchedMetadata.Count == 0)
            {
                MessageBox.Show("No matching images found!");
                return;
            }

            currentFiltered = matchedMetadata.Select(x => x.Url).ToList();
            await DisplayImages(currentFiltered);

        }

        private async Task<string> GetMetadataAsync(string imageUrl)
        {
            try
            {
                string filename = Path.GetFileName(imageUrl); // extract only filename

                using (HttpClient client = new HttpClient())
                {
                    string apiUrl = $"http://127.0.0.1:8000/get_metadata?filename={filename}";
                    var response = await client.GetAsync(apiUrl);

                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        return json;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Metadata fetch error: {ex.Message}");
            }
            return null;
        }

        private async Task DisplayImages(List<string> imageUrls)
        {
            foreach (string imageUrl in imageUrls)
            {
                Panel imgPanel = new Panel
                {
                    Width = 150,
                    Height = 150,
                    Margin = new Padding(10, 10, 10, 10),

                    BackColor = ColorTranslator.FromHtml("#0A4E6E"),
                    BorderStyle = BorderStyle.Fixed3D
                };

                PictureBox pic = new PictureBox
                {
                    Width = 140,
                    Height = 140,
                    Location = new Point(5, 5),
                    SizeMode = PictureBoxSizeMode.Zoom
                };

                try
                {
                    using (HttpClient client = new HttpClient())
                    using (var stream = await client.GetStreamAsync(imageUrl))
                    {
                        pic.Image = Image.FromStream(stream);
                    }
                }
                catch
                {
                    // skip broken images
                }


                imgPanel.Controls.Add(pic);

                pic.Click += (s, e) =>
                {
                    new picturedetail("SEARCH", imageUrl).ShowDialog();
                };
                flowLayoutPanel1.Controls.Add(imgPanel);
            }
        }

        private void dateTimePicker2_ValueChanged(object sender, EventArgs e)
        {

        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {

        }
    }

}