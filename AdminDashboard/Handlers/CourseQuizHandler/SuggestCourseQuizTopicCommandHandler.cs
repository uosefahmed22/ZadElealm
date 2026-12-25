using AdminDashboard.Commands.CourseQuizCommand;
using AdminDashboard.Mappers;
using AdminDashboard.Services.QuizWriting;
using MediatR;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Specifications.Course;
using ZadElealm.Core.Specifications.Quiz;

namespace AdminDashboard.Handlers.CourseQuizHandler;

public sealed class SuggestCourseQuizTopicCommandHandler : IRequestHandler<SuggestCourseQuizTopicCommand, ApiResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IQuizWriter _quizWriter;

    public SuggestCourseQuizTopicCommandHandler(IUnitOfWork unitOfWork, IQuizWriter quizWriter)
    {
        _unitOfWork = unitOfWork;
        _quizWriter = quizWriter;
    }

    public async Task<ApiResponse> Handle(SuggestCourseQuizTopicCommand request, CancellationToken cancellationToken)
    {
        var draft = await _unitOfWork.Repository<CourseQuizDraft>()
            .GetEntityWithSpecAsync(new CourseQuizDraftSpecification(request.CourseId), cancellationToken);
        var course = await _unitOfWork.Repository<Course>()
            .GetEntityWithSpecNoTrackingAsync(new CourseWithVideosAndCategorySpecification(request.CourseId), cancellationToken);
        if (draft == null || course == null)
            return new ApiResponse(404);

        try
        {
            var lessons = course.Videos.OrderBy(video => video.OrderInCourse).ThenBy(video => video.Id).Select(video => video.Title);
            var topic = await _quizWriter.SuggestTopicAsync(
                new CourseOutline(course.Name, course.Description, course.Category?.Name, lessons.ToList()),
                cancellationToken);
            if (topic == null)
                return new ApiResponse(422, "أسماء الدروس لا توضح موضوع الكورس. اكتب الموضوع بنفسك.");

            draft.Write(topic, draft.ReadQuestions());
            await _unitOfWork.Complete(cancellationToken);
            return new ApiResponse(200, "كُتب موضوع مقترح. راجعه قبل كتابة الأسئلة.");
        }
        catch (QuizWriterException exception)
        {
            return new ApiResponse(502, exception.Message);
        }
    }
}
