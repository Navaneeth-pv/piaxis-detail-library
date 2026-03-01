import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DetailService, Detail, SuggestResponse } from './services/detail.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit {

  title='PiAxis'
  // Details list
  details: Detail[] = [];
  isLoading = false;
  errorMessage = '';

  // Search
  searchQuery = '';

  // Suggest form dropdowns
  hostElements = ['External Wall', 'Window', 'Internal Wall'];
  adjacentElements = ['Slab', 'External Wall', 'Floor'];
  exposureOptions = ['External', 'Internal'];

  selectedHost = '';
  selectedAdjacent = '';
  selectedExposure = '';

  // Suggestion result
  suggestion: SuggestResponse | null = null;
  isSuggesting = false;
  suggestError = '';

  constructor(private detailService: DetailService) {}

  ngOnInit(): void {
    this.loadAllDetails();
  }

  // Load all details
  loadAllDetails(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.detailService.getAllDetails().subscribe({
      next: (data) => {
        this.details = data;
        this.isLoading = false;
      },
      error: (err) => {
        this.errorMessage = 'Failed to load details. Is the API running?';
        this.isLoading = false;
        console.error(err);
      }
    });
  }

  // Search
  onSearch(): void {
    if (!this.searchQuery.trim()) {
      this.loadAllDetails();
      return;
    }
    this.isLoading = true;
    this.detailService.searchDetails(this.searchQuery).subscribe({
      next: (data) => {
        this.details = data;
        this.isLoading = false;
      },
      error: (err) => {
        this.errorMessage = 'Search failed.';
        this.isLoading = false;
        console.error(err);
      }
    });
  }

  // Clear search
  clearSearch(): void {
    this.searchQuery = '';
    this.suggestion = null;
    this.loadAllDetails();
  }

  // Suggest detail
  onSuggest(): void {
    if (!this.selectedHost || !this.selectedAdjacent || !this.selectedExposure) {
      this.suggestError = 'Please select all three fields.';
      return;
    }
    this.suggestError = '';
    this.suggestion = null;
    this.isSuggesting = true;

    this.detailService.suggestDetail(
      this.selectedHost,
      this.selectedAdjacent,
      this.selectedExposure
    ).subscribe({
      next: (result) => {
        this.suggestion = result;
        this.isSuggesting = false;
      },
      error: (err) => {
        this.suggestError = 'Suggestion request failed.';
        this.isSuggesting = false;
        console.error(err);
      }
    });
  }
}