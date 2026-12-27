namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// رأس نموذج يجمع ورقاً ووثائق إلكترونية (الوثائق العامة والكميات والمواد): مصدره ومن عليه للورق، وما يُوقَّع في النظام مصدره
    /// الإدارة وتواقيعه من خطوات نوعه
    /// </summary>
    public interface ISupervisionDocumentForm : ISupervisionDocumentHeaderForm
    {
        /// <summary>1 من الإدارة، 2 وارد من الفرع التنفيذي</summary>
        int Source { get; }
        List<SupervisionPersonFormDto>? People { get; }
    }
}
