using AllesApp.Models;
using AllesApp.Services.Supabase;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace AllesApp.Services.ToDo
{
    public class ToDoService
    {
        private readonly SupabaseRepository<TaskItem>? _repo;
        public ToDoService(SupabaseRepository<TaskItem>? repo = null)
        {
            _repo = repo;
        }
        public async Task LoadTasksAsync()
        {
            if (_repo == null) return;

        }
        public async Task UpdateTaskAsync(TaskItem task)
        {
            if (_repo == null)
                return;

            await _repo.UpdateAsync(task.Id, task);
        }
        public async Task UpdateTaskStatusAsync(TaskItem task, bool isCompleted)
        {
            if (_repo == null)
                return;

            task.IsCompleted = isCompleted;

            await _repo.UpdateAsync(task.Id, task);
        }
        public async Task DeleteTaskAsync()
        {
            if (_repo == null) return;
            // Implement the logic to delete a task
        }

        public async Task GetAllListsAsync()
        {
        }
        public async Task<List<TaskItem>> GetAllTasksAsync()
        {
            if (_repo == null)
                return new List<TaskItem>();
            var tasks = await _repo.GetAllAsync();
            var allTasks = new List<TaskItem>();
            foreach (var task in tasks)
            {
                allTasks.Add(task);
            }
            return allTasks.ToList();
        }
        public async Task<List<TaskItem>> GetTasksByDayAsync(DateTime date)
        {
            if (_repo == null) 
                return new List<TaskItem>();
            var tasks = await _repo.GetAllAsync();
            return tasks
                        .Where(t => t.DueAt.Date == date.Date)
                        .ToList();
        }
        public async Task<List<TaskItem>> GetUnfinishedTasksByDayAsync(DateTime date)
        {
            var tasks = await GetTasksByDayAsync(date);
            
            return tasks.Where(t => !t.IsCompleted)
                        .OrderBy(t => t.DueAt)
                        .ToList();
        }
    }
}

