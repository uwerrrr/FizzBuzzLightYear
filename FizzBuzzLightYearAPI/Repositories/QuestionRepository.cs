using FizzBuzzLightYearAPI.Context;
using FizzBuzzLightYearAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace FizzBuzzLightYearAPI.Repositories;

public class QuestionRepository
{
    private readonly APIDbContext _context;

    public QuestionRepository(APIDbContext context)
    {
        _context = context;
    }

    public async Task<List<int>> GetUsedNumbersAsync(Guid sessionId)
    {
        return await _context.Questions
            .Where(q => q.SessionId == sessionId)
            .Select(q => q.Number)
            .ToListAsync();
    }

    public async Task AddQuestionAsync(Question question)
    {
        _context.Questions.Add(question);
        await _context.SaveChangesAsync();
    }
}
