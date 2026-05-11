import http from 'k6/http';
import { sleep, check } from 'k6';

export const options = {
    vus: 20,           // 20 виртуальных пользователей одновременно
    duration: '30s',   // тест длится 30 секунд
    thresholds: {
        http_req_duration: ['p(95)<50', 'p(99)<100'], // SLA: 95% запросов < 50мс, 99% < 100мс
    },
};

export default function () {
    // Важно: использовать порт из настроек launchSettings.json (5182)
    const res = http.get('http://localhost:5182/api/performance/data-adv');

    // Логируем только "медленные" запросы для анализа
    if (res.timings.duration >= 20) {
        console.log(`⚠️ Медленный запрос: ${res.timings.duration}ms`);
    }

    // Проверяем каждый запрос
    check(res, {
        'status is 200': (r) => r.status === 200,
        'cache hit (< 20ms)': (r) => r.timings.duration < 20,
        'body has data': (r) => r.json('data') !== undefined,
    });

    sleep(0.5); // пауза между запросами от каждого пользователя
}
