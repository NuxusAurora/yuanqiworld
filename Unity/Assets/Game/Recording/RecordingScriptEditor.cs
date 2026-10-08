using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace YuanQi3D.Recording
{
    // Pure document operations. Each operation validates a copy before the desk accepts it.
    public static class RecordingScriptEditor
    {
        private static float Start(RecordingScript script,int index) => script.TimeAt(index);
        private static void Index(RecordingScript script,int index)
        { if(index<0 || index>=script.steps.Length) throw new ArgumentException("片段不存在。"); }
        private static RecordingStep Clone(RecordingStep step) => JsonUtility.FromJson<RecordingStep>(JsonUtility.ToJson(step));
        private static RecordingKeyframe Clone(RecordingKeyframe key,float time) => new RecordingKeyframe
        {time=time,position=key.position,rotation=key.rotation,fov=key.fov,ease=key.ease};
        private static RecordingKeyframe[] Ordered(IEnumerable<RecordingKeyframe> keys) =>
            keys.OrderBy(k=>k.time).GroupBy(k=>k.time).Select(g=>g.Last()).ToArray();
        private static RecordingScript Finish(RecordingScript result)
        {
            // Arithmetic may put the last shifted key one float ULP beyond the new end.
            foreach(var key in result.camera) key.time=Mathf.Min(key.time,result.Duration);
            result.Validate(); return result;
        }

        public static RecordingScript Replace(RecordingScript source,int index,RecordingStep replacement)
        {
            Index(source,index);
            if(replacement==null || !RecordingScript.Finite(replacement.duration) || replacement.duration<.1f || replacement.duration>120)
                throw new ArgumentException("每段时长必须在 0.1–120 秒。");
            var result=source.Copy(); float start=Start(source,index),end=start+source.steps[index].duration;
            float change=replacement.duration-source.steps[index].duration;
            result.steps[index]=Clone(replacement);
            foreach(var key in result.camera)
                if(key.time>start && key.time<=end) key.time=start+(key.time-start)*replacement.duration/source.steps[index].duration;
                else if(key.time>end) key.time+=change;
            return Finish(result);
        }

        public static RecordingScript Insert(RecordingScript source,int index,RecordingStep step)
        {
            if(index<0 || index>source.steps.Length || step==null) throw new ArgumentException("插入位置或片段无效。");
            var result=source.Copy(); float start=Start(source,index);
            var anchor=Clone(RecordingCamera.Evaluate(source.camera,start),start);
            foreach(var key in result.camera) if(key.time>=start) key.time+=step.duration;
            var steps=result.steps.ToList(); steps.Insert(index,Clone(step)); result.steps=steps.ToArray();
            // The inserted segment holds the boundary view until the user authors or records it.
            result.camera=Ordered(result.camera.Concat(new[] {anchor,Clone(anchor,start+step.duration)}));
            return Finish(result);
        }

        public static RecordingScript Delete(RecordingScript source,int index)
        {
            Index(source,index); if(source.steps.Length==1) throw new ArgumentException("至少保留一个片段。");
            var result=source.Copy(); float start=Start(source,index),end=start+source.steps[index].duration;
            var entering=RecordingCamera.Evaluate(source.camera,start);
            var exiting=RecordingCamera.Evaluate(source.camera,end);
            var keys=result.camera.Where(k=>k.time<start || k.time>end)
                .Select(k=>Clone(k,k.time>end?k.time-(end-start):k.time)).ToList();
            if(index==source.steps.Length-1) keys.Add(Clone(entering,start));
            else
            {
                bool cut=entering.position!=exiting.position || entering.rotation!=exiting.rotation || entering.fov!=exiting.fov;
                if(cut && start>0)
                {
                    float previous=keys.Where(k=>k.time<start).Max(k=>k.time);
                    float before=start-Mathf.Min(.001f,(start-previous)*.5f);
                    if(before>previous && before<start) keys.Add(Clone(RecordingCamera.Evaluate(source.camera,before),before));
                }
                var anchor=Clone(exiting,start); if(cut) anchor.ease="cut"; keys.Add(anchor);
            }
            result.camera=Ordered(keys);
            result.steps=result.steps.Where((s,i)=>i!=index).ToArray(); return Finish(result);
        }

        public static RecordingScript Move(RecordingScript source,int index,int destination)
        {
            Index(source,index); Index(source,destination);
            var result=source.Copy(); var steps=result.steps.ToList(); var moving=steps[index];
            steps.RemoveAt(index); steps.Insert(destination,moving); result.steps=steps.ToArray();
            // The camera is a global track, independent of action ordering.
            return Finish(result);
        }

        public static RecordingScript RecordFree(RecordingScript source,int index,float duration,IReadOnlyList<RecordingKeyframe> samples)
        {
            Index(source,index); var step=source.steps[index];
            if(step.kind!="free" || !RecordingScript.Finite(duration) || duration<.1f || duration>step.duration || samples==null)
                throw new ArgumentException("自由拍摄时长或采样无效。");
            var result=source.Copy(); float start=Start(source,index),oldEnd=start+step.duration,end=start+duration;
            var outside=result.camera.Where(k=>k.time<start || k.time>oldEnd)
                .Select(k=>Clone(k,k.time>oldEnd?k.time+duration-step.duration:k.time)).ToArray();
            var recorded=Ordered(samples.Where(k=>k!=null && k.time>=start && k.time<=end).Select(k=>Clone(k,k.time)));
            if(recorded.Length<2 || recorded[0].time!=start || recorded.Last().time!=end)
                throw new ArgumentException("自由路径缺少开始或结束镜头。");
            int budget=4096-outside.Length;
            if(budget<2) throw new ArgumentException("镜头数量已满，请删除部分关键帧再录制自由段。");
            result.steps[index].duration=duration;
            budget=Math.Min(budget,recorded.Length);
            while(true)
            {
                var retained=Enumerable.Range(0,budget).Select(i=>recorded[(int)Math.Round(i*(recorded.Length-1.0)/(budget-1))]);
                result.camera=Ordered(outside.Concat(retained));
                if(Encoding.UTF8.GetByteCount(result.ToJson())<=RecordingScript.MaxJsonBytes) break;
                if(budget==2) throw new ArgumentException("镜头数据超过 JSON 容量，请减少现有关键帧。");
                budget=Math.Max(2,budget*3/4);
            }
            return Finish(result);
        }
    }
}
