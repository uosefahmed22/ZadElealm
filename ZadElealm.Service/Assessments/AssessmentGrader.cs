using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.ServiceDto;

namespace ZadElealm.Service.Assessments;

internal static class AssessmentGrader
{
    public static ApiDataResponse? ValidateAnswers(
        AssessmentForm form,
        IReadOnlyList<StudentAnswerDto> answers)
    {
        if (answers.Count > form.Questions.Count ||
            answers.Any(answer => answer.QuestionId <= 0 || answer.ChoiceId <= 0) ||
            answers.Select(answer => answer.QuestionId).Distinct().Count() != answers.Count)
        {
            return new ApiDataResponse(400, null, "إجابات الاختبار غير صالحة");
        }

        var questions = form.Questions.ToDictionary(question => question.Id);
        foreach (var answer in answers)
        {
            if (!questions.TryGetValue(answer.QuestionId, out var question) ||
                question.Choices.All(choice => choice.Id != answer.ChoiceId))
            {
                return new ApiDataResponse(400, null, "إحدى الإجابات لا تنتمي إلى هذا الاختبار");
            }
        }

        return null;
    }

    public static AssessmentGrade Grade(
        AssessmentForm form,
        IReadOnlyList<StudentAnswerDto> answers,
        int passingScore)
    {
        var answersByQuestion = answers.ToDictionary(answer => answer.QuestionId);
        var correctAnswers = form.Questions.Count(question =>
            answersByQuestion.TryGetValue(question.Id, out var answer) &&
            question.Choices.Any(choice => choice.Id == answer.ChoiceId && choice.IsCorrect));
        var score = (correctAnswers * 100) / form.Questions.Count;

        return new AssessmentGrade(
            score,
            score >= passingScore,
            form.Questions.Count,
            correctAnswers);
    }
}

internal sealed record AssessmentGrade(
    int Score,
    bool IsCompleted,
    int TotalQuestions,
    int CorrectAnswers);
