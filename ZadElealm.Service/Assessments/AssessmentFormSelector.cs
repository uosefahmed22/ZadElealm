using System.Security.Cryptography;
using System.Text;
using ZadElealm.Core.Models;

namespace ZadElealm.Service.Assessments;

// Picks the form a student answers: the one they already have, otherwise a stable choice per student.
internal static class AssessmentFormSelector
{
    public static AssessmentForm? Select(
        Assessment assessment,
        string userId,
        int? preferredFormId = null)
    {
        var forms = assessment.Forms
            .Where(form => form.IsActive &&
                form.Questions.Count > 0 &&
                form.Questions.All(question =>
                    question.Choices.Count >= 2 && question.Choices.Count(choice => choice.IsCorrect) == 1))
            .OrderBy(form => form.Id)
            .ToList();
        if (forms.Count == 0)
            return null;

        var preferredForm = preferredFormId.HasValue
            ? forms.FirstOrDefault(form => form.Id == preferredFormId.Value)
            : null;
        if (preferredForm != null)
            return preferredForm;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{assessment.Id}:{userId}"));
        var index = (int)(BitConverter.ToUInt32(hash, 0) % (uint)forms.Count);
        return forms[index];
    }
}
