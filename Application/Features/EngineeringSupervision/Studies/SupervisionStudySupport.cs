using Application.Common;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Archives;
using Application.Features.EngineeringSupervision.Projects;

namespace Application.Features.EngineeringSupervision.Studies
{
    /// <summary>
    /// ملف الدراسة من مشروع الإشراف (قراءة فقط). الحدّ مشروع الإشراف نفسه لا فرع الدراسة: من يملك ViewSupervisionStudyFiles
    /// يرى ملف الدراسة التي فُتح لها مشروع في فرعه، ولا يحتاج أي صلاحية من صلاحيات الدراسات.
    /// </summary>
    public class SupervisionStudySupport
    {
        private readonly SupervisionProjectSupport _projects;
        private readonly StudyArchiveSupport _archives;

        public SupervisionStudySupport(SupervisionProjectSupport projects, StudyArchiveSupport archives)
        {
            _projects = projects;
            _archives = archives;
        }

        /// <summary>رقم مشروع الدراسة والإصدار الذي فُتح عليه مشروع الإشراف</summary>
        public async Task<(int StudyProjectId, int? OpenedVersion)> StudyOfAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            return project.StudyProjectId is int studyId
                ? (studyId, project.StudyVersion)
                : throw new InvalidOperationException("هذا المشروع أُدخل بلا دراسة — لا ملف دراسة له");
        }

        /// <summary>المخططات كما تُطبع: بلا المرفوض، وللمعماري آخر نسخة معتمدة. ما ليس في هذه القائمة لا يُنزَّل</summary>
        public Task<List<StudyArchiveDrawingDto>> DrawingsAsync(int studyProjectId) =>
            _archives.DrawingsAsync(studyProjectId, withRejected: false);
    }
}
