using JournalApp.Services;
using JournalApp.Models;
using JournalApp.Components.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;

namespace JournalApp.Components.Pages
{
    // Code-behind for the Entries page.
    // Demonstrates Separation of Concerns (SoC) by keeping UI logic separate from markup.
    // Implements Dependency Injection (DI) to access services.

    public partial class Entries
    {
        [Inject] public JournalService JournalService { get; set; } = default!;
        [Inject] public NavigationManager Navigation { get; set; } = default!;

        [Inject] public IDialogService DialogService { get; set; } = default!;
        [Inject] public ISnackbar Snackbar { get; set; } = default!;

        private List<JournalEntry> entries = new();
        private bool isLoading = true;
        private int currentPage = 1;
        private int pageSize = 12;
        private int totalPages = 1;
        private int totalEntries = 0;
        private string errorMessage = string.Empty; // For graceful error state handling

        // Search and filter properties
        private string searchTerm = "";
        private DateTime? filterStartDate;
        private DateTime? filterEndDate;
        private string selectedMood = "";
        private string selectedTag = "";
        private bool showFilters = false;

        protected override async Task OnInitializedAsync()
        {
            try 
            {
                // No more app-wide PIN verification needed in this version
                await LoadEntriesAsync();

                await LoadEntriesAsync();
            }
            catch (Exception ex)
            {
                // Error Handling: Graceful degradation instead of application crash
                errorMessage = "An unexpected error occurred while loading entries.";
                Console.WriteLine($"[ERROR] Entries.OnInitializedAsync: {ex.Message}");
            }
        }

        private async Task LoadEntriesAsync()
        {
            isLoading = true;
            try
            {
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    entries = await JournalService.SearchEntriesAsync(searchTerm);
                    totalEntries = entries.Count;
                    totalPages = 1;
                }
                else if (filterStartDate.HasValue || filterEndDate.HasValue || !string.IsNullOrEmpty(selectedMood) || !string.IsNullOrEmpty(selectedTag))
                {
                    var filtered = await JournalService.GetAllEntriesAsync(1, 1000);
                    
                    if (filterStartDate.HasValue) filtered = filtered.Where(e => e.EntryDate >= filterStartDate.Value).ToList();
                    if (filterEndDate.HasValue) filtered = filtered.Where(e => e.EntryDate <= filterEndDate.Value).ToList();
                    if (!string.IsNullOrEmpty(selectedMood)) filtered = filtered.Where(e => e.PrimaryMood == selectedMood).ToList();
                    if (!string.IsNullOrEmpty(selectedTag)) filtered = filtered.Where(e => e.Tags != null && e.Tags.Contains(selectedTag)).ToList();
                    
                    entries = filtered;
                    totalEntries = entries.Count;
                    totalPages = 1;
                }
                else
                {
                    totalEntries = await JournalService.GetTotalEntriesCountAsync();
                    totalPages = (int)Math.Ceiling((double)totalEntries / pageSize);
                    entries = await JournalService.GetAllEntriesAsync(currentPage, pageSize);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading entries: {ex.Message}");
            }
            finally
            {
                isLoading = false;
            }
        }

        private async Task SearchEntries()
        {
            currentPage = 1;
            await LoadEntriesAsync();
        }

        private void ToggleFilters() => showFilters = !showFilters;

        private async Task HandleSearchKeyUp(KeyboardEventArgs e)
        {
            if (e.Key == "Enter") await SearchEntries();
        }

        private async Task OnPageChanged(int page)
        {
            currentPage = page;
            await LoadEntriesAsync();
        }

        private async Task ApplyAllFilters()
        {
            currentPage = 1;
            await LoadEntriesAsync();
        }

        private async Task ClearFilters()
        {
            searchTerm = "";
            filterStartDate = null;
            filterEndDate = null;
            selectedMood = "";
            selectedTag = "";
            currentPage = 1;
            await LoadEntriesAsync();
        }

        private async Task HandleEntryClick(JournalEntry entry)
        {
            if (string.IsNullOrEmpty(entry.Pin))
            {
                ViewEntry(entry.Id);
                return;
            }

            // Challenge for PIN
            var parameters = new DialogParameters { ["TargetPin"] = entry.Pin };
            var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.ExtraSmall };
            var dialog = await DialogService.ShowAsync<JournalPinChallengeDialog>("Unlock Journal", parameters, options);
            var result = await dialog.Result;

            if (result != null && !result.Canceled)
            {
                ViewEntry(entry.Id);
            }
        }

        private void ViewEntry(int entryId) => Navigation.NavigateTo($"/create-edit-entry/{entryId}");

        private async Task ConfirmDelete(int id)
        {
            // [SECURITY]: Check if the entry is protected
            var entryToDelete = entries.FirstOrDefault(e => e.Id == id);
            if (entryToDelete == null) return;

            if (!string.IsNullOrEmpty(entryToDelete.Pin))
            {
                var parameters = new DialogParameters { ["TargetPin"] = entryToDelete.Pin };
                var options = new DialogOptions { CloseButton = true, MaxWidth = MaxWidth.ExtraSmall };
                var dialog = await DialogService.ShowAsync<JournalPinChallengeDialog>("Security Verification", parameters, options);
                var result = await dialog.Result;

                if (result == null || result.Canceled) return;
            }

            // Standard confirmation
            var confirmParameters = new DialogParameters();
            confirmParameters.Add("ContentText", "Are you sure you want to delete this entry? This action cannot be undone.");
            confirmParameters.Add("ButtonText", "Delete");
            confirmParameters.Add("Color", MudBlazor.Color.Error);

            var confirmOptions = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.ExtraSmall };
            var confirmDialog = await DialogService.ShowAsync<ConfirmationDialog>("Delete Entry", confirmParameters, confirmOptions);
            var confirmResult = await confirmDialog.Result;

            if (confirmResult != null && !confirmResult.Canceled)
            {
                var success = await JournalService.DeleteEntryAsync(id);
                if (success)
                {
                    Snackbar.Add("Entry deleted successfully", Severity.Success);
                    await LoadEntriesAsync();
                }
                else
                {
                    Snackbar.Add("Failed to delete entry", Severity.Error);
                }
            }
        }

        protected MudBlazor.Color GetMoodColor(MoodCategory category)
        {
            return category switch
            {
                MoodCategory.Positive => MudBlazor.Color.Success,
                MoodCategory.Neutral => MudBlazor.Color.Info,
                MoodCategory.Negative => MudBlazor.Color.Error,
                _ => MudBlazor.Color.Default
            };
        }

        protected string GetMoodEmoji(MoodCategory category)
        {
            return category switch
            {
                MoodCategory.Positive => "😊",
                MoodCategory.Neutral => "😐",
                MoodCategory.Negative => "😔",
                _ => "😐"
            };
        }
    }
}
