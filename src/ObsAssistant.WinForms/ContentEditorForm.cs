using System.Windows.Forms;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using ObsAssistant.Core.Repositories;

namespace ObsAssistant.WinForms;

public partial class ContentEditorForm : Form
{
    private readonly ContentItem _item;
    private readonly IPublicationService? _publicationService;
    private readonly IContentRepository? _contentRepository;
    private readonly List<ContentItem> _contentItems;

    private ComboBox typeCombo;
    private Label titleLbl;
    private TextBox titleTxt;
    private Label artistLbl;
    private TextBox artistTxt;
    private Label hostLbl;
    private TextBox hostTxt;
    private Label artLbl;
    private TextBox artTxt;
    private Button artBtn;
    private Button saveBtn;

    public ContentEditorForm(ContentItem item, IPublicationService publicationService, IContentRepository contentRepository, List<ContentItem> contentItems)
    {
        _item = item;
        _publicationService = publicationService;
        _contentRepository = contentRepository;
        _contentItems = contentItems;

        SetupUI();
    }

    private void SetupUI()
    {
        this.Text = $"Edit: {_item.Title}";
        this.Size = new System.Drawing.Size(400, 350);

        typeCombo = new ComboBox { Text = _item.Type, Left = 20, Top = 20, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        typeCombo.Items.AddRange(new string[] { "Track", "Show" });

        titleLbl = new Label { Text = "Title:", Left = 230, Top = 20, Width = 100 };
        titleTxt = new TextBox { Text = _item.Title, Left = 340, Top = 20, Width = 200 };

        artistLbl = new Label { Text = "Artist:", Left = 230, Top = 60, Width = 100 };
        artistTxt = new TextBox { Text = _item.Artist, Left = 340, Top = 60, Width = 200 };

        hostLbl = new Label { Text = "Host Name:", Left = 230, Top = 100, Width = 100 };
        hostTxt = new TextBox { Text = _item.HostName, Left = 340, Top = 100, Width = 200 };

        artLbl = new Label { Text = "Artwork Path:", Left = 230, Top = 140, Width = 100 };
        artTxt = new TextBox { Text = _item.ArtworkPath, Left = 340, Top = 140, Width = 200, ReadOnly = true };
        artBtn = new Button { Text = "Browse", Left = 550, Top = 138, Width = 50 };

        saveBtn = new Button { Text = "Save", Left = 340, Top = 220, Width = 100 };

        typeCombo.SelectedIndexChanged += (s, e) => {
            if (typeCombo.SelectedItem != null)
            {
                _item.Type = typeCombo.SelectedItem.ToString();
                UpdateUI();
            }
        };

        titleTxt.TextChanged += (s, e) => _item.Title = titleTxt.Text;
        artistTxt.TextChanged += (s, e) => _item.Artist = artistTxt.Text;
        hostTxt.TextChanged += (s, e) => _item.HostName = hostTxt.Text;

        artBtn.Click += (s, e) => {
            using var ofd = new System.Windows.Forms.OpenFileDialog { Filter = "Images|*.jpg;*.png;*.bmp" };
            if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                _item.ArtworkPath = ofd.FileName;
                artTxt.Text = ofd.FileName;
            }
        };

        saveBtn.Click += async (s, e) => {
            try
            {
                if (_publicationService != null)
                {
                    await _publicationService.PublishAsync(_item);
                }

                if (_contentRepository != null)
                {
                    await _contentRepository.SaveItemsAsync(_contentItems);
                }

                MessageBox.Show("Saved and published successfully.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving/publishing: {ex.Message}");
            }
            this.Close();
        };

        this.Controls.AddRange(new Control[] { typeCombo, titleLbl, titleTxt, artistLbl, artistTxt, hostLbl, hostTxt, artLbl, artTxt, artBtn, saveBtn });

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (_item.Type == "Track")
        {
            artistLbl.Visible = true;
            artistTxt.Visible = true;
            hostLbl.Visible = false;
            hostTxt.Visible = false;
        }
        else
        {
            artistLbl.Visible = false;
            artistTxt.Visible = false;
            hostLbl.Visible = true;
            hostTxt.Visible = true;

            artistTxt.Clear();
            hostTxt.Clear();
        }
    }
}
