import { useEffect, useState } from 'react';
import api from '../api/client';

const STATUS_MAP = {
  0: { label: 'Pending', cls: 'bg-amber-500/15 text-amber-300 border-amber-500/30' },
  1: { label: 'Confirmed', cls: 'bg-emerald-500/15 text-emerald-300 border-emerald-500/30' },
  2: { label: 'Expired', cls: 'bg-slate-700/40 text-slate-400 border-slate-600' },
  3: { label: 'Cancelled', cls: 'bg-rose-500/15 text-rose-300 border-rose-500/30' },
};

export default function MyBookingsPage() {
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);

  const loadBookings = async () => {
    try {
      const { data } = await api.get('/bookings/my');
      setBookings(data);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadBookings();
  }, []);

  const handleAction = async (id, action) => {
    await api.post(`/bookings/${id}/${action}`);
    loadBookings();
  };

  if (loading) return <p className="text-slate-400">Loading your bookings...</p>;

  return (
    <div>
      <h2 className="text-2xl font-bold mb-6">My Bookings</h2>
      {bookings.length === 0 ? (
        <div className="p-8 text-center bg-slate-900 border border-slate-800 rounded-xl text-slate-400">
          You haven&apos;t booked any seats yet.
        </div>
      ) : (
        <div className="space-y-3">
          {bookings.map((b) => {
            const st = STATUS_MAP[b.status] || STATUS_MAP[2];
            return (
              <div
                key={b.id}
                className="p-4 bg-slate-900 border border-slate-800 rounded-xl flex flex-wrap items-center justify-between gap-4"
              >
                <div>
                  <div className="flex items-center gap-3">
                    <h3 className="font-semibold text-white">{b.eventTitle}</h3>
                    <span className={`text-xs px-2.5 py-0.5 rounded-full border ${st.cls}`}>
                      {st.label}
                    </span>
                  </div>
                  <p className="text-sm text-slate-400 mt-1">
                    Seat <span className="text-slate-200 font-medium">{b.seatNumber}</span> • ₹{b.amount} •{' '}
                    {new Date(b.createdAt).toLocaleString()}
                  </p>
                </div>

                <div className="flex gap-2">
                  {b.status === 0 && (
                    <button
                      onClick={() => handleAction(b.id, 'confirm')}
                      className="px-3.5 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-500 text-xs font-medium cursor-pointer"
                    >
                      Confirm
                    </button>
                  )}
                  {(b.status === 0 || b.status === 1) && (
                    <button
                      onClick={() => handleAction(b.id, 'cancel')}
                      className="px-3.5 py-1.5 rounded-lg bg-rose-600/80 hover:bg-rose-500 text-xs font-medium cursor-pointer"
                    >
                      Cancel
                    </button>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}