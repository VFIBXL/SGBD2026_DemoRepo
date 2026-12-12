using WinPubsCourseApiClient.Models;
using WinPubsCourseApiClient.Services;

namespace WinPubsCourseApiClient
{
    public partial class Form1 : Form
    {
        // Adresse de PubsCourse.API (profil "http" de son launchSettings.json).
        private const string ApiBaseUrl = "http://localhost:5096/";

        // UN SEUL HttpClient pour toute l'application : en créer un par appel épuise les sockets.
        private static readonly HttpClient HttpClient = new HttpClient
        {
            BaseAddress = new Uri(ApiBaseUrl),
            Timeout = TimeSpan.FromSeconds(10)
        };

        private readonly AuthorsApiClient _authorsApi;

        public Form1()
        {
            InitializeComponent();

            _authorsApi = new AuthorsApiClient(HttpClient);

            dataGrid.ReadOnly = true;
            dataGrid.AllowUserToAddRows = false;
            dataGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }

        // "async void" est permis UNIQUEMENT pour les gestionnaires d'événements.
        private async void btLoadData_Click(object? sender, EventArgs e)
        {
            btLoadData.Enabled = false;          // empêche les doubles clics pendant l'appel
            Cursor = Cursors.WaitCursor;

            try
            {
                // await : l'interface reste réactive pendant l'appel HTTP
                List<AuthorDto> authors = await _authorsApi.GetAllAsync();

                // Le DataGridView crée une colonne par propriété publique de AuthorDto.
                dataGrid.DataSource = authors;
                Text = $"Auteurs ({authors.Count})";
            }
            catch (ApiException ex)
            {
                // L'API a répondu avec une erreur (4xx/5xx) : message issu du ProblemDetails
                MessageBox.Show(this, ex.Message, $"Erreur de l'API ({(int)ex.StatusCode})",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (HttpRequestException ex)
            {
                // Pas de réponse du tout : API non démarrée, mauvaise URL...
                MessageBox.Show(this, $"Impossible de joindre l'API ({ApiBaseUrl}).\nEst-elle démarrée ?\n\n{ex.Message}",
                                "API injoignable", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (TaskCanceledException)
            {
                // Timeout de HttpClient dépassé
                MessageBox.Show(this, "L'API ne répond pas (délai dépassé).", "Délai dépassé",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                btLoadData.Enabled = true;
            }
        }
    }
}
