using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using baroc_intens.Data;
using baroc_intens.Models;
using baroc_intens.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace baroc_intens;

public sealed partial class MainWindow : Window
{
    // Deze service gebruikt de app om gebruikers in te laten loggen.
    private readonly AuthService _authService = new();
    // Deze service haalt storingsaanvragen op en bewaart wijzigingen.
    private readonly IncidentRequestService _incidentRequestService = new();
    // Hier wordt opgeslagen wie op dit moment is ingelogd.
    private AppUser? _currentUser;

    public MainWindow()
    {
        // Bouw het venster op met de onderdelen uit het XAML-bestand.
        InitializeComponent();
        // Geef invoervelden een vaste kleur bij het bewegen van de muis.
        ApplyStableInputHoverAppearance(UsernameBox);
        ApplyStableInputHoverAppearance(PasswordBox);
    }

    private static void ApplyStableInputHoverAppearance(Control input)
    {
        // Maak kleuren die het invoerveld gebruikt bij muisbeweging.
        var backgroundBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
            Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 255));
        var borderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
            Microsoft.UI.ColorHelper.FromArgb(255, 203, 213, 225));
        var foregroundBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
            Microsoft.UI.Colors.Black);

        // Kies de juiste naam voor een tekstveld of keuzelijst.
        var resourcePrefix = input is ComboBox ? "ComboBox" : "TextControl";
        // Zet de vaste kleuren in het invoerveld.
        input.Resources[$"{resourcePrefix}BackgroundPointerOver"] = backgroundBrush;
        input.Resources[$"{resourcePrefix}BorderBrushPointerOver"] = borderBrush;
        input.Resources[$"{resourcePrefix}ForegroundPointerOver"] = foregroundBrush;
        input.Resources[$"{resourcePrefix}PlaceholderForegroundPointerOver"] = foregroundBrush;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Laat zien dat de database wordt klaargezet.
            LoginMessage.Text = "Database wordt voorbereid...";
            LoginMessage.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.Colors.Black);
            await DatabaseInitializer.InitializeAsync();
            // De database is klaar, dus de gebruiker kan proberen in te loggen.
            LoginMessage.Text = string.Empty;
            LoginButton.IsEnabled = true;
        }
        catch (Exception exception)
        {
            // Laat een fout zien als de database niet kan worden geopend.
            LoginMessage.Text = $"De database kon niet worden geopend: {exception.Message}";
        }
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        // Stop tijdelijk nieuwe klikacties terwijl wordt ingelogd.
        LoginButton.IsEnabled = false;
        LoginMessage.Text = string.Empty;
        try
        {
            // Controleer de ingevulde gebruikersnaam en het wachtwoord.
            var user = await _authService.AuthenticateAsync(UsernameBox.Text, PasswordBox.Password);
            if (user is null)
            {
                LoginMessage.Text = "Gebruikersnaam of wachtwoord is onjuist.";
                return;
            }

            // Bewaar de ingelogde gebruiker en toon zijn gegevens.
            _currentUser = user;
            UserDisplayName.Text = user.DisplayName;
            UserRoleLabel.Text = GetRoleName(user.Role);
            // Bepaal welke tekst op de werkknop past bij de rol.
            WorkButton.Content = user.Role == UserRole.Sales
                ? "Storingsaanvragen beheren"
                : "Storingsaanvragen bekijken";
            // Verberg het loginscherm en toon het hoofdscherm.
            LoginView.Visibility = Visibility.Collapsed;
            ApplicationView.Visibility = Visibility.Visible;
            ShowDashboard();
        }
        catch (Exception exception)
        {
            // Laat zien dat het inloggen niet gelukt is.
            LoginMessage.Text = $"Inloggen is niet gelukt: {exception.Message}";
        }
        finally
        {
            // Maak de login-knop weer beschikbaar.
            LoginButton.IsEnabled = true;
        }
    }

    private void DashboardButton_Click(object sender, RoutedEventArgs e)
    {
        // Open het dashboard wanneer op deze knop wordt geklikt.
        ShowDashboard();
    }

    private async void WorkButton_Click(object sender, RoutedEventArgs e)
    {
        // Open de lijst met storingsaanvragen.
        await ShowIncidentRequestsAsync();
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        // Wis de ingelogde gebruiker en alle formuliergegevens.
        _currentUser = null;
        UsernameBox.Text = string.Empty;
        PasswordBox.Password = string.Empty;
        ContentHost.Children.Clear();
        // Toon weer het inlogscherm.
        ApplicationView.Visibility = Visibility.Collapsed;
        LoginView.Visibility = Visibility.Visible;
    }

    private void ShowDashboard()
    {
        // Stop als er geen gebruiker is ingelogd.
        if (_currentUser is null)
        {
            return;
        }

        // Maak het oude scherm leeg.
        ContentHost.Children.Clear();
        // Voeg de grote titel van het dashboard toe.
        ContentHost.Children.Add(new TextBlock
        {
            Text = $"Dashboard {GetRoleName(_currentUser.Role)}",
            FontSize = 30,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.Colors.Black)
        });
        // Voeg een begroeting voor de ingelogde gebruiker toe.
        ContentHost.Children.Add(new TextBlock
        {
            Text = $"Goedemorgen {_currentUser.DisplayName}, welkom bij Barroc Intens.",
            FontSize = 16,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        });

        // Maak een knop om naar storingsaanvragen te gaan.
        var actionButton = new Button
        {
            Content = _currentUser.Role == UserRole.Sales
                ? "Storingsaanvragen beheren"
                : "Binnengekomen storingen bekijken",
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 220, 230, 241)),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 184, 200, 217)),
            BorderThickness = new Thickness(1),
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };
        // Open storingsaanvragen wanneer op de knop wordt geklikt.
        actionButton.Click += async (_, _) => await ShowIncidentRequestsAsync();
        ContentHost.Children.Add(actionButton);
    }

    private async Task ShowIncidentRequestsAsync(string? successMessage = null)
    {
        // Haal de ingelogde gebruiker op.
        var currentUser = _currentUser;
        if (currentUser is null)
        {
            return;
        }

        // Maak het bestaande scherm leeg.
        ContentHost.Children.Clear();
        // Controleer welke rol de gebruiker heeft en of de pagina mag openen.
        var isSales = currentUser.Role == UserRole.Sales;
        var requiredRole = isSales ? UserRole.Sales : UserRole.Maintenance;
        RoleAuthorization.RequireRole(currentUser, requiredRole);

        try
        {
            // Toon de juiste paginatitel voor deze rol.
            AddPageTitle(isSales ? "Storingsaanvragen" : "Binnengekomen storingsaanvragen");
            if (!string.IsNullOrWhiteSpace(successMessage))
            {
                // Toon een bericht na opslaan of aanpassen.
                ContentHost.Children.Add(new TextBlock
                {
                    Text = successMessage,
                    Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                        Microsoft.UI.Colors.Black)
                });
            }

            // Haal alle klanten op die gebruikt kunnen worden op deze pagina.
            var customers = await _incidentRequestService.GetCustomersForIncidentRequestsAsync(currentUser);
            if (isSales)
            {
                // Sales-medewerkers krijgen ook het formulier voor een nieuwe aanvraag.
                CreateRequestForm(customers);
            }

            // Haal de aanvragen op die horen bij de rol van de gebruiker.
            var requests = isSales
                ? await _incidentRequestService.GetForSalesAsync(currentUser)
                : await _incidentRequestService.GetForMaintenanceAsync(currentUser);

            // Maak een keuzelijst om op klant te filteren.
            var customerFilter = new ComboBox
            {
                Header = "Filter op klant",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
                BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.ColorHelper.FromArgb(255, 203, 213, 225)),
                Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
            };
            ApplyStableInputHoverAppearance(customerFilter);
            // Voeg de optie toe om alle klanten te bekijken.
            customerFilter.Items.Add(new ComboBoxItem { Content = "Alle klanten" });
            // Voeg elke klant toe aan de filterlijst.
            foreach (var customer in customers)
            {
                customerFilter.Items.Add(new ComboBoxItem
                {
                    Content = customer.Name,
                    Tag = customer.Id
                });
            }

            // Begin met de optie 'Alle klanten'.
            customerFilter.SelectedIndex = 0;
            var requestsHost = new StackPanel { Spacing = 14 };
            // Toon alleen de aanvragen die bij de gekozen klant horen.
            void ShowFilteredRequests()
            {
                requestsHost.Children.Clear();
                var selectedCustomerId = (customerFilter.SelectedItem as ComboBoxItem)?.Tag as int?;
                var filteredRequests = selectedCustomerId is int customerId
                    ? requests.Where(request => request.CustomerId == customerId).ToList()
                    : requests;

                if (filteredRequests.Count == 0)
                {
                    // Toon een bericht als er niets gevonden is.
                    requestsHost.Children.Add(new TextBlock
                    {
                        Text = requests.Count == 0
                            ? "Er zijn nog geen storingsaanvragen."
                            : "Er zijn geen storingsaanvragen voor deze klant.",
                        FontSize = 16,
                        Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                            Microsoft.UI.Colors.Black)
                    });
                    return;
                }

                // Maak voor elke aanvraag een zichtbaar kaartje.
                foreach (var request in filteredRequests)
                {
                    AddIncidentCard(request, isSales, customers, requestsHost);
                }
            }

            // Filter opnieuw wanneer de gebruiker een klant kiest.
            customerFilter.SelectionChanged += (_, _) => ShowFilteredRequests();
            ContentHost.Children.Add(customerFilter);
            ContentHost.Children.Add(requestsHost);
            ShowFilteredRequests();
        }
        catch (Exception)
        {
            // Toon een algemeen foutbericht als laden mislukt.
            ContentHost.Children.Clear();
            AddPageTitle("Storingsaanvragen");
            ContentHost.Children.Add(new TextBlock
            {
                Text = "De storingsaanvragen konden niet worden geladen. Probeer het opnieuw.",
                TextWrapping = TextWrapping.Wrap,
                Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.Colors.Black)
            });
        }
    }

    private void CreateRequestForm(List<Customer> customers, IncidentRequest? existing = null)
    {
        // Maak een wit kader rond het formulier.
        var form = new Border
        {
            Padding = new Thickness(20),
            CornerRadius = new CornerRadius(12),
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 221, 227, 234)),
            BorderThickness = new Thickness(1)
        };
        // Zet alle formulieronderdelen onder elkaar.
        var fields = new StackPanel { Spacing = 12 };
        // Kies de titel voor een nieuwe aanvraag of een bestaande aanvraag.
        fields.Children.Add(new TextBlock
        {
            Text = existing is null ? "Nieuwe storingsaanvraag" : "Storingsaanvraag bewerken",
            FontSize = 20,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        });

        // Maak een keuzelijst voor de klant.
        var customerSelector = new ComboBox
        {
            Header = "Klant *",
            PlaceholderText = "Selecteer een klant",
            ItemsSource = customers,
            DisplayMemberPath = nameof(Customer.Name),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 203, 213, 225)),
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };
        ApplyStableInputHoverAppearance(customerSelector);
        // Vul bij bewerken automatisch de oude klant in.
        if (existing is not null)
        {
            customerSelector.SelectedItem = customers.FirstOrDefault(customer => customer.Id == existing.CustomerId);
        }

        // Maak het veld voor de titel.
        var titleBox = new TextBox
        {
            Header = "Titel *",
            PlaceholderText = "Korte omschrijving van de storing",
            MaxLength = 120,
            Text = existing?.Title ?? string.Empty,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 203, 213, 225)),
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };
        ApplyStableInputHoverAppearance(titleBox);
        // Maak het veld voor een lange omschrijving.
        var descriptionBox = new TextBox
        {
            Header = "Omschrijving *",
            PlaceholderText = "Beschrijf de storing",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 90,
            MaxLength = 2000,
            Text = existing?.Description ?? string.Empty,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 203, 213, 225)),
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };
        ApplyStableInputHoverAppearance(descriptionBox);
        // Maak het veld voor de locatie van de storing.
        var locationBox = new TextBox
        {
            Header = "Locatie *",
            PlaceholderText = "Adres of locatie van de machine",
            MaxLength = 200,
            Text = existing?.Location ?? string.Empty,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 248, 250, 252)),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 203, 213, 225)),
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };
        ApplyStableInputHoverAppearance(locationBox);

        // Maak een plek voor foutmeldingen of succesmeldingen.
        var feedback = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };
        // Maak de opslaan-knop.
        var saveButton = new Button
        {
            Content = existing is null ? "Aanvraag opslaan" : "Wijzigingen opslaan",
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 220, 230, 241)),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 184, 200, 217)),
            BorderThickness = new Thickness(1),
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        };

        // Voer deze code uit wanneer op opslaan wordt geklikt.
        saveButton.Click += async (_, _) =>
        {
            var user = _currentUser;
            if (user is null)
            {
                return;
            }

            // Stop tijdelijke dubbele opslagen.
            saveButton.IsEnabled = false;
            feedback.Text = string.Empty;
            try
            {
                // Controleer of er een klant is gekozen.
                if (customerSelector.SelectedItem is not Customer selectedCustomer)
                {
                    feedback.Text = "Selecteer een klant.";
                    return;
                }

                if (existing is null)
                {
                    // Maak een nieuwe storingsaanvraag aan.
                    await _incidentRequestService.CreateAsync(
                        user, selectedCustomer.Id, titleBox.Text, descriptionBox.Text, locationBox.Text);
                }
                else
                {
                    // Bewaar de wijzigingen van een bestaande aanvraag.
                    await _incidentRequestService.UpdateAsync(
                        user, existing.Id, selectedCustomer.Id, titleBox.Text, descriptionBox.Text, locationBox.Text);
                }

                // Ga terug naar de lijst en toon een succesbericht.
                await ShowIncidentRequestsAsync(existing is null
                    ? "De storingsaanvraag is succesvol aangemaakt."
                    : "De storingsaanvraag is succesvol aangepast.");
            }
            catch (ArgumentException exception)
            {
                // Toon een duidelijke fout over verkeerde invoer.
                feedback.Text = exception.Message;
                feedback.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.Colors.Black);
            }
            catch (Exception)
            {
                // Toon een algemene fout als opslaan mislukt.
                feedback.Text = "Opslaan is niet gelukt. Controleer de invoer en probeer opnieuw.";
                feedback.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.Colors.Black);
            }
            finally
            {
                // Maak de opslaan-knop weer beschikbaar.
                saveButton.IsEnabled = true;
            }
        };

        // Voeg alle velden samen toe aan het formulier.
        fields.Children.Add(customerSelector);
        fields.Children.Add(titleBox);
        fields.Children.Add(descriptionBox);
        fields.Children.Add(locationBox);
        fields.Children.Add(feedback);
        fields.Children.Add(saveButton);
        form.Child = fields;
        // Plaats het formulier op het scherm.
        ContentHost.Children.Add(form);
    }

    private void AddIncidentCard(
        IncidentRequest request,
        bool allowEdit,
        List<Customer> customers,
        Panel? destination = null)
    {
        // Maak een wit kaartje voor een storingsaanvraag.
        var card = new Border
        {
            Padding = new Thickness(18),
            CornerRadius = new CornerRadius(12),
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White),
            BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.ColorHelper.FromArgb(255, 221, 227, 234)),
            BorderThickness = new Thickness(1)
        };
        // Plaats alle gegevens in een groep onder elkaar.
        var details = new StackPanel { Spacing = 6 };
        // Toon de titel van de storing.
        details.Children.Add(new TextBlock
        {
            Text = request.Title,
            FontSize = 19,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        });
        // Toon de klantnaam en huidige status.
        details.Children.Add(new TextBlock
        {
            Text = $"{request.Customer?.Name ?? "Onbekende klant"}  •  {GetStatusName(request.Status)}",
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.Colors.Black)
        });
        // Toon de volledige omschrijving.
        details.Children.Add(new TextBlock
        {
            Text = request.Description,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        });
        // Toon waar de storing zich bevindt.
        details.Children.Add(new TextBlock
        {
            Text = $"Locatie: {request.Location}",
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        });
        // Toon wie de aanvraag heeft aangemaakt en wanneer.
        details.Children.Add(new TextBlock
        {
            Text = $"Aangemeld door {request.CreatedByUser?.DisplayName ?? "onbekend"} op {request.CreatedAt:dd-MM-yyyy HH:mm}",
            FontSize = 12,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
        });

        if (allowEdit)
        {
            // Sales-medewerkers mogen deze aanvraag bewerken.
            var editButton = new Button
            {
                Content = "Bewerken",
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.ColorHelper.FromArgb(255, 220, 230, 241)),
                BorderBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                    Microsoft.UI.ColorHelper.FromArgb(255, 184, 200, 217)),
                BorderThickness = new Thickness(1),
                Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
            };
            // Open het formulier met de gegevens van deze aanvraag.
            editButton.Click += (_, _) => CreateRequestForm(customers, request);
            details.Children.Add(editButton);
        }

        card.Child = details;
        // Plaats het kaartje op de gevraagde plek op het scherm.
        (destination ?? ContentHost).Children.Add(card);
    }

    private void AddPageTitle(string title)
    {
        // Maak en toon een grote pagina-titel.
        ContentHost.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 28,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                Microsoft.UI.Colors.Black)
        });
    }

    private static string GetStatusName(IncidentStatus status)
    {
        // Zet een technische status om in Nederlandse tekst.
        return status switch
        {
            IncidentStatus.Open => "Nieuw",
            IncidentStatus.InProgress => "In behandeling",
            IncidentStatus.Closed => "Afgerond",
            _ => "Onbekend"
        };
    }

    private static string GetRoleName(UserRole role)
    {
        // Zet een technische gebruikersrol om in Nederlandse tekst.
        return role switch
        {
            UserRole.Sales => "Sales",
            UserRole.Maintenance => "Maintenance",
            _ => "Onbekende rol"
        };
    }
}
