using JournalApp.Services;
using JournalApp.Data;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace JournalApp.Components.Pages
{
    
    /// Analytics page showing comprehensive insights - demonstrates data visualization.
    /// Following coursework concepts: Dependency Injection, Data Aggregation, and Component Lifecycle.
    
    public partial class Analytics
    {

        [Inject] public AnalyticsService AnalyticsService { get; set; } = default!;
        [Inject] public NavigationManager Navigation { get; set; } = default!;
        [Inject] public ISnackbar Snackbar { get; set; } = default!;

        private AnalyticsData? analytics;
        private bool isLoading = true;
        private string errorMessage = string.Empty; // Graceful error handling
        private DateTime? startDate;
        private DateTime? endDate;

        private DateRange _dateRange
        {
            get => new DateRange(startDate, endDate);
            set
            {
                startDate = value.Start;
                endDate = value.End;
            }
        }

        protected override async Task OnInitializedAsync()
        {


            // No more app-wide PIN verification needed.
            
            // Default to last 30 days
            endDate = DateTime.Today;
            startDate = DateTime.Today.AddDays(-30);
            
            try 
            {
                await LoadAnalyticsAsync();
            }
            catch (Exception ex)
            {
                // Error Handling: Catching exceptions during initialization
                errorMessage = "Failed to initialize analytics view.";
                Console.WriteLine($"[ERROR] Analytics.OnInitializedAsync: {ex.Message}");
            }
        }

        private async Task UpdateAnalytics()
        {
            errorMessage = string.Empty;
            await LoadAnalyticsAsync();
        }

        private async Task LoadAnalyticsAsync()
        {
            try
            {
                // Get analytics for current user
                analytics = await AnalyticsService.GetAnalyticsAsync(startDate, endDate);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading analytics: {ex.Message}");
            }
            finally
            {
                isLoading = false;
            }
        }
    }
}
